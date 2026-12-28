using System.Buffers.Binary;
using System.IO.Compression;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using ViadhaiFarms.Api.Features.Products;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Tests;

public sealed class ProductImageStorageTests
{
    [Fact]
    public async Task MoreThanMaximumImagesAreRejectedBeforeOpeningAnyFiles()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var storage = CreateStorage(directory);
            var files = Enumerable.Range(0, ProductImageStorage.MaximumImagesPerUpload + 1)
                .Select(index => (IFormFile)new FormFile(
                    Stream.Null,
                    0,
                    1,
                    "images",
                    $"image-{index}.png"))
                .ToArray();

            var (images, errors) = await storage.SaveAsync(files, CancellationToken.None);

            Assert.Null(images);
            Assert.Contains("images", errors!.Keys);
            Assert.Empty(Directory.GetFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ValidPngIsSavedWithServerGeneratedName()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var storage = CreateStorage(directory);
            await using var input = new MemoryStream(CreateValidPng());
            var file = new FormFile(input, 0, input.Length, "images", "buyer-name.png");

            var (images, errors) = await storage.SaveAsync([file], CancellationToken.None);

            Assert.Null(errors);
            var stored = Assert.Single(images!);
            Assert.Equal("image/png", stored.ContentType);
            Assert.EndsWith(".png", stored.FileName);
            Assert.NotEqual("buyer-name.png", stored.FileName);
            Assert.NotNull(storage.FindPath(stored.FileName));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("fake.png")]
    [InlineData("image.jpg")]
    public async Task InvalidOrMismatchedImageContentIsRejected(string fileName)
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var storage = CreateStorage(directory);
            var bytes = fileName == "fake.png"
                ? System.Text.Encoding.UTF8.GetBytes("not an image")
                : CreateValidPng();
            await using var input = new MemoryStream(bytes);
            var file = new FormFile(input, 0, input.Length, "images", fileName);

            var (images, errors) = await storage.SaveAsync([file], CancellationToken.None);

            Assert.Null(images);
            Assert.Contains("images[0]", errors!.Keys);
            Assert.Empty(Directory.GetFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task PngWithCorruptChunkChecksumIsRejected()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var storage = CreateStorage(directory);
            var bytes = CreateValidPng();
            bytes[^13] ^= 0xff;
            await using var input = new MemoryStream(bytes);
            var file = new FormFile(input, 0, input.Length, "images", "corrupt.png");

            var (images, errors) = await storage.SaveAsync([file], CancellationToken.None);

            Assert.Null(images);
            Assert.Contains("images[0]", errors!.Keys);
            Assert.Empty(Directory.GetFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task OversizedImageIsRejectedBeforeWritingToDisk()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var storage = CreateStorage(directory);
            await using var input = new MemoryStream(new byte[ProductImageStorage.MaximumImageBytes + 1]);
            var file = new FormFile(
                input,
                0,
                input.Length,
                "images",
                "large.png");

            var (images, errors) = await storage.SaveAsync([file], CancellationToken.None);

            Assert.Null(images);
            Assert.Contains("images[0]", errors!.Keys);
            Assert.Empty(Directory.GetFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task UploadingProductImagePersistsMetadataAndImageRemovalDeletesTheFile()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var options = new DbContextOptionsBuilder<FarmsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            await using var database = new FarmsDbContext(options);
            var storage = CreateStorage(directory);
            var service = new ProductService(database, storage);
            var product = await service.CreateAsync(new ProductRequest
            {
                Type = "Erode Special",
                Price = 100,
                Currency = "INR",
                Unit = "kg",
                ShortDescription = "Carefully prepared turmeric.",
                Specification = "Whole dried fingers.",
                Uses = "Culinary and ingredient applications."
            }, CancellationToken.None);
            await using var input = new MemoryStream(CreateValidPng());
            var file = new FormFile(input, 0, input.Length, "images", "turmeric.png");

            var outcome = await service.UploadImagesAsync(product.Id, [file], CancellationToken.None);

            Assert.Null(outcome.Errors);
            var image = Assert.Single(outcome.Images!);
            Assert.True(image.IsPrimary);
            var imagePath = storage.FindPath(Path.GetFileName(image.ImageUrl));
            Assert.NotNull(imagePath);
            Assert.True(File.Exists(imagePath));
            Assert.True(await service.DeleteImageAsync(product.Id, image.Id, CancellationToken.None));
            Assert.False(File.Exists(imagePath));
            Assert.Empty(await database.ProductImages.ToListAsync());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static ProductImageStorage CreateStorage(string directory)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:ProductImagesPath"] = directory
            })
            .Build();
        var environment = new TestWebHostEnvironment();
        return new ProductImageStorage(configuration, environment);
    }

    private static string CreateTemporaryDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"viadhai-images-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static byte[] CreateValidPng()
    {
        using var output = new MemoryStream();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header, 1);
        BinaryPrimitives.WriteUInt32BigEndian(header[4..], 1);
        header[8] = 8;
        header[9] = 6;
        WriteChunk(output, "IHDR", header);

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            zlib.Write([0, 255, 255, 255, 255]);
        }

        WriteChunk(output, "IDAT", compressed.ToArray());
        WriteChunk(output, "IEND", []);
        return output.ToArray();
    }

    private static void WriteChunk(Stream output, string name, ReadOnlySpan<byte> data)
    {
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)data.Length);
        output.Write(header);

        var typeAndData = new byte[4 + data.Length];
        System.Text.Encoding.ASCII.GetBytes(name, typeAndData);
        data.CopyTo(typeAndData.AsSpan(4));
        output.Write(typeAndData);
        BinaryPrimitives.WriteUInt32BigEndian(header, CalculateCrc(typeAndData));
        output.Write(header);
    }

    private static uint CalculateCrc(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1;
            }
        }

        return ~crc;
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "ViadhaiFarms.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
