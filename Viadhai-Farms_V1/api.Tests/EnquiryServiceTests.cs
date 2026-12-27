using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Features.Enquiries;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Tests;

public sealed class EnquiryServiceTests
{
    [Fact]
    public async Task EnquiryIsSavedAndSentThroughSmtp()
    {
        await using var database = CreateDatabase();
        await SeedProductAsync(database);
        await using var smtpServer = new TestSmtpServer();
        var logger = new RecordingLogger<EnquiryService>();
        var sender = new SmtpEnquiryEmailSender(Options.Create(new SmtpSettings
        {
            Host = IPAddress.Loopback.ToString(),
            Port = smtpServer.Port,
            FromAddress = "farms@example.test",
            AdminRecipient = "admin@example.test",
            UseStartTls = false
        }));
        var service = new EnquiryService(database, sender, logger);

        var outcome = await service.CreateAsync(ValidRequest(), 42, CancellationToken.None);
        var message = await smtpServer.ReceivedMessage;

        Assert.False(outcome.ProductNotFound);
        Assert.NotNull(outcome.Enquiry);
        Assert.Equal(1, await database.Enquiries.CountAsync());
        Assert.Contains("Product: Erode Special", message);
        Assert.Contains("Company: Example Imports", message);
        Assert.Contains("Contact person: Buyer Example", message);
        Assert.Contains("Quantity: 125.5 kg", message);
        Assert.True(
            message.Replace("=\n", string.Empty, StringComparison.Ordinal)
                .Contains("Please share the export specifications.", StringComparison.Ordinal),
            message);
        Assert.DoesNotContain(logger.Entries, entry => entry.Level == LogLevel.Error);
    }

    [Fact]
    public async Task FailedSmtpDeliveryKeepsTheEnquiryAndLogsTheError()
    {
        await using var database = CreateDatabase();
        await SeedProductAsync(database);
        var unusedPort = GetClosedPort();
        var logger = new RecordingLogger<EnquiryService>();
        var sender = new SmtpEnquiryEmailSender(Options.Create(new SmtpSettings
        {
            Host = IPAddress.Loopback.ToString(),
            Port = unusedPort,
            FromAddress = "farms@example.test",
            AdminRecipient = "admin@example.test",
            UseStartTls = false
        }));
        var service = new EnquiryService(database, sender, logger);

        var outcome = await service.CreateAsync(ValidRequest(), 42, CancellationToken.None);

        Assert.False(outcome.ProductNotFound);
        Assert.NotNull(outcome.Enquiry);
        Assert.Equal(1, await database.Enquiries.CountAsync());
        Assert.Contains(logger.Entries, entry =>
            entry.Level == LogLevel.Error && entry.Exception is SmtpException);
    }

    private static FarmsDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<FarmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FarmsDbContext(options);
    }

    private static async Task SeedProductAsync(FarmsDbContext database)
    {
        database.Products.Add(new Product
        {
            Type = "Erode Special",
            Price = 100m,
            Currency = "INR",
            Unit = "kg",
            ShortDescription = "Carefully prepared turmeric.",
            Specification = "Whole dried turmeric fingers.",
            Uses = "Culinary applications.",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await database.SaveChangesAsync();
    }

    private static CreateEnquiryRequest ValidRequest() =>
        new()
        {
            ProductId = 1,
            BuyerCompanyName = "Example Imports",
            BuyerContactName = "Buyer Example",
            BuyerEmail = "buyer@example.test",
            BuyerMobile = "+14155550123",
            BuyerCountry = "United States",
            QuantityRequired = 125.5m,
            QuantityUnit = "kg",
            Message = "Please share the export specifications."
        };

    private static int GetClosedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        private readonly ConcurrentBag<(LogLevel Level, Exception? Exception)> entries = [];

        public IReadOnlyCollection<(LogLevel Level, Exception? Exception)> Entries => entries;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            entries.Add((logLevel, exception));
    }

    private sealed class TestSmtpServer : IAsyncDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly TaskCompletionSource<string> receivedMessage =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Task serverTask;

        public TestSmtpServer()
        {
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            serverTask = ServeOneMessageAsync();
        }

        public int Port { get; }
        public Task<string> ReceivedMessage => receivedMessage.Task.WaitAsync(TimeSpan.FromSeconds(10));

        public async ValueTask DisposeAsync()
        {
            listener.Stop();
            try
            {
                await serverTask;
            }
            catch (SocketException)
            {
            }
        }

        private async Task ServeOneMessageAsync()
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            await using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true)
            {
                NewLine = "\r\n",
                AutoFlush = true
            };

            await writer.WriteLineAsync("220 localhost ESMTP");
            var inData = false;
            var message = new StringBuilder();
            while (await reader.ReadLineAsync() is { } line)
            {
                if (inData)
                {
                    if (line == ".")
                    {
                        receivedMessage.TrySetResult(message.ToString());
                        inData = false;
                        await writer.WriteLineAsync("250 Message accepted");
                    }
                    else
                    {
                        message.AppendLine(line.StartsWith("..", StringComparison.Ordinal)
                            ? line[1..]
                            : line);
                    }

                    continue;
                }

                if (line.StartsWith("EHLO ", StringComparison.OrdinalIgnoreCase)
                    || line.StartsWith("HELO ", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250 localhost");
                }
                else if (line.StartsWith("MAIL FROM:", StringComparison.OrdinalIgnoreCase)
                         || line.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase)
                         || line.StartsWith("RSET", StringComparison.OrdinalIgnoreCase)
                         || line.StartsWith("NOOP", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250 OK");
                }
                else if (line.Equals("DATA", StringComparison.OrdinalIgnoreCase))
                {
                    inData = true;
                    await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                }
                else if (line.Equals("QUIT", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("221 Bye");
                    return;
                }
                else
                {
                    await writer.WriteLineAsync("250 OK");
                }
            }
        }
    }
}
