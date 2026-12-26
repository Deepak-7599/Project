using System.Buffers;
using Microsoft.AspNetCore.Http;

namespace ViadhaiFarms.Api.Features.Products;

public sealed class ProductImageStorage : IProductImageStorage
{
    public const int MaximumImagesPerUpload = 10;
    public const int MaximumImageBytes = 5 * 1024 * 1024;
    public const int MaximumRequestBytes = 55 * 1024 * 1024;

    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly uint[] PngCrcTable = CreatePngCrcTable();
    private readonly string storagePath;

    public ProductImageStorage(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredPath = configuration["Storage:ProductImagesPath"];
        storagePath = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ViadhaiFarms",
                "ProductImages")
            : Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(environment.ContentRootPath, configuredPath);
        storagePath = Path.GetFullPath(storagePath);
    }

    public async Task<(
        IReadOnlyList<StoredProductImage>? Images,
        IReadOnlyDictionary<string, string[]>? Errors)> SaveAsync(
        IReadOnlyList<IFormFile> files,
        CancellationToken cancellationToken)
    {
        if (files.Count is < 1 or > MaximumImagesPerUpload)
        {
            return Invalid(
                "images",
                $"Upload between 1 and {MaximumImagesPerUpload} images at a time.");
        }

        var prepared = new List<(byte[] Bytes, string Extension, string ContentType)>(files.Count);
        for (var index = 0; index < files.Count; index++)
        {
            var file = files[index];
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            {
                return Invalid($"images[{index}]", "Only JPEG, PNG, and WebP images are supported.");
            }

            if (file.Length is <= 0 or > MaximumImageBytes)
            {
                return Invalid($"images[{index}]", "Each image must be between 1 byte and 5 MiB.");
            }

            await using var input = file.OpenReadStream();
            using var output = new MemoryStream((int)Math.Min(file.Length, MaximumImageBytes));
            var buffer = ArrayPool<byte>.Shared.Rent(81920);
            try
            {
                var total = 0;
                while (true)
                {
                    var read = await input.ReadAsync(buffer.AsMemory(), cancellationToken);
                    if (read == 0)
                    {
                        break;
                    }

                    total += read;
                    if (total > MaximumImageBytes)
                    {
                        return Invalid($"images[{index}]", "Each image must not exceed 5 MiB.");
                    }

                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }

            var bytes = output.ToArray();
            var contentType = GetContentType(bytes);
            if (contentType is null || !ExtensionMatches(extension, contentType))
            {
                return Invalid(
                    $"images[{index}]",
                    "The image content must be a valid JPEG, PNG, or WebP matching its file extension.");
            }

            prepared.Add((bytes, extension, contentType));
        }

        Directory.CreateDirectory(storagePath);
        var stored = new List<StoredProductImage>(prepared.Count);
        var storedSuccessfully = false;
        try
        {
            foreach (var image in prepared)
            {
                var fileName = $"{Guid.NewGuid():N}{image.Extension}";
                var fullPath = Path.Combine(storagePath, fileName);
                stored.Add(new StoredProductImage(fileName, image.ContentType));
                await File.WriteAllBytesAsync(fullPath, image.Bytes, cancellationToken);
            }
            storedSuccessfully = true;
            return (stored, null);
        }
        finally
        {
            if (!storedSuccessfully)
            {
                foreach (var image in stored)
                {
                    File.Delete(Path.Combine(storagePath, image.FileName));
                }
            }
        }
    }

    public StoredProductImage? Find(string fileName)
    {
        if (!IsGeneratedImageName(fileName))
        {
            return null;
        }

        var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };
        var fullPath = Path.Combine(storagePath, fileName);
        return contentType is not null && File.Exists(fullPath)
            ? new StoredProductImage(fileName, contentType)
            : null;
    }

    public string? FindPath(string fileName) =>
        Find(fileName) is { } image ? Path.Combine(storagePath, image.FileName) : null;

    public Task DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (IsGeneratedImageName(fileName))
        {
            var fullPath = Path.Combine(storagePath, fileName);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        return Task.CompletedTask;
    }

    private static (IReadOnlyList<StoredProductImage>?, IReadOnlyDictionary<string, string[]>?) Invalid(
        string field,
        string message) =>
        (null, new Dictionary<string, string[]> { [field] = [message] });

    private static string? GetContentType(ReadOnlySpan<byte> bytes)
    {
        if (IsValidPng(bytes))
        {
            return "image/png";
        }

        if (bytes.Length >= 4 &&
            bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff &&
            bytes[^2] == 0xff && bytes[^1] == 0xd9 &&
            HasJpegFrame(bytes))
        {
            return "image/jpeg";
        }

        if (IsValidWebP(bytes))
        {
            return "image/webp";
        }

        return null;
    }

    private static bool IsValidPng(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 45 || !bytes[..8].SequenceEqual(PngSignature))
        {
            return false;
        }

        var position = 8;
        var firstChunk = true;
        var hasImageData = false;
        while (position <= bytes.Length - 12)
        {
            var chunkLength = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(
                bytes.Slice(position, 4));
            if (chunkLength > int.MaxValue || chunkLength > bytes.Length - position - 12)
            {
                return false;
            }

            var chunkType = bytes.Slice(position + 4, 4);
            if (firstChunk)
            {
                if (!chunkType.SequenceEqual("IHDR"u8) || chunkLength != 13)
                {
                    return false;
                }

                var width = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(
                    bytes.Slice(position + 8, 4));
                var height = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(
                    bytes.Slice(position + 12, 4));
                if (!IsAllowedDimension(width, height))
                {
                    return false;
                }

                firstChunk = false;
            }

            if (chunkType.SequenceEqual("IDAT"u8))
            {
                hasImageData = true;
            }

            var chunkCrc = CalculatePngCrc(bytes.Slice(position + 4, checked((int)chunkLength) + 4));
            var expectedCrc = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(
                bytes.Slice(position + 8 + (int)chunkLength, 4));
            if (chunkCrc != expectedCrc)
            {
                return false;
            }

            position += checked((int)chunkLength) + 12;
            if (chunkType.SequenceEqual("IEND"u8))
            {
                return hasImageData && chunkLength == 0 && position == bytes.Length;
            }
        }

        return false;
    }

    private static bool ExtensionMatches(string extension, string contentType) =>
        contentType switch
        {
            "image/jpeg" => extension is ".jpg" or ".jpeg",
            "image/png" => extension == ".png",
            "image/webp" => extension == ".webp",
            _ => false
        };

    private static bool HasJpegFrame(ReadOnlySpan<byte> bytes)
    {
        var position = 2;
        var hasFrame = false;
        while (position < bytes.Length - 4)
        {
            if (bytes[position++] != 0xff)
            {
                return false;
            }

            while (position < bytes.Length && bytes[position] == 0xff)
            {
                position++;
            }

            if (position >= bytes.Length)
            {
                return false;
            }

            var marker = bytes[position++];
            if (marker == 0xda)
            {
                if (!hasFrame || position > bytes.Length - 2)
                {
                    return false;
                }

                var scanHeaderLength = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(
                    bytes.Slice(position, 2));
                return scanHeaderLength >= 2 &&
                       scanHeaderLength <= bytes.Length - position &&
                       position + scanHeaderLength < bytes.Length - 2;
            }

            if (marker is 0xd8 or 0xd9 || marker is >= 0xd0 and <= 0xd7 or 0x01)
            {
                continue;
            }

            if (position > bytes.Length - 2)
            {
                return false;
            }

            var segmentLength = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(
                bytes.Slice(position, 2));
            if (segmentLength < 2 || segmentLength > bytes.Length - position)
            {
                return false;
            }

            if (marker is >= 0xc0 and <= 0xc3 or >= 0xc5 and <= 0xc7 or >= 0xc9 and <= 0xcb or >= 0xcd and <= 0xcf)
            {
                if (segmentLength < 8 ||
                    !IsAllowedDimension(
                        System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(
                            bytes.Slice(position + 5, 2)),
                        System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(
                            bytes.Slice(position + 3, 2))))
                {
                    return false;
                }

                hasFrame = true;
            }

            position += segmentLength;
        }

        return false;
    }

    private static bool IsAllowedDimension(uint width, uint height) =>
        width is > 0 and <= 20000 &&
        height is > 0 and <= 20000 &&
        (ulong)width * height <= 100_000_000;

    private static bool IsValidWebP(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 20 ||
            !bytes[..4].SequenceEqual("RIFF"u8) ||
            !bytes[8..12].SequenceEqual("WEBP"u8) ||
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[4..8]) != bytes.Length - 8)
        {
            return false;
        }

        var position = 12;
        var hasImageData = false;
        while (position <= bytes.Length - 8)
        {
            var chunkType = bytes.Slice(position, 4);
            var chunkLength = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(
                bytes.Slice(position + 4, 4));
            var paddedLength = (ulong)chunkLength + (chunkLength & 1);
            var nextPosition = (ulong)position + 8 + paddedLength;
            if (nextPosition > (ulong)bytes.Length)
            {
                return false;
            }

            var data = bytes.Slice(position + 8, (int)chunkLength);
            if (chunkType.SequenceEqual("VP8 "u8))
            {
                if (data.Length < 10 ||
                    data[3] != 0x9d || data[4] != 0x01 || data[5] != 0x2a)
                {
                    return false;
                }

                var width = (uint)(System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(6, 2)) & 0x3fff);
                var height = (uint)(System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(8, 2)) & 0x3fff);
                if (!IsAllowedDimension(width, height))
                {
                    return false;
                }

                hasImageData = true;
            }
            else if (chunkType.SequenceEqual("VP8L"u8))
            {
                if (data.Length < 5 || data[0] != 0x2f)
                {
                    return false;
                }

                var width = (uint)(1 + data[1] + ((data[2] & 0x3f) << 8));
                var height = (uint)(1 + ((data[2] >> 6) | (data[3] << 2) | ((data[4] & 0x0f) << 10)));
                if (!IsAllowedDimension(width, height))
                {
                    return false;
                }

                hasImageData = true;
            }
            else if (chunkType.SequenceEqual("VP8X"u8))
            {
                if (data.Length < 10)
                {
                    return false;
                }

                var width = 1u + ReadUInt24LittleEndian(data.Slice(4, 3));
                var height = 1u + ReadUInt24LittleEndian(data.Slice(7, 3));
                if (!IsAllowedDimension(width, height))
                {
                    return false;
                }
            }

            position = (int)nextPosition;
        }

        return hasImageData && position == bytes.Length;
    }

    private static uint ReadUInt24LittleEndian(ReadOnlySpan<byte> bytes) =>
        (uint)(bytes[0] | (bytes[1] << 8) | (bytes[2] << 16));

    private static uint CalculatePngCrc(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var value in bytes)
        {
            crc = PngCrcTable[(crc ^ value) & 0xff] ^ (crc >> 8);
        }

        return ~crc;
    }

    private static uint[] CreatePngCrcTable()
    {
        var table = new uint[256];
        for (var index = 0; index < table.Length; index++)
        {
            var crc = (uint)index;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1;
            }

            table[index] = crc;
        }

        return table;
    }

    private static bool IsGeneratedImageName(string fileName)
    {
        if (fileName.Length is < 36 or > 37 ||
            !Guid.TryParseExact(fileName[..32], "N", out _) ||
            fileName[32] != '.')
        {
            return false;
        }

        return Path.GetExtension(fileName).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".webp";
    }
}
