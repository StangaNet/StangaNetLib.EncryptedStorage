using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StangaNetLib.Core.Common;
using StangaNetLib.EncryptedStorage.Abstractions;
using StangaNetLib.EncryptedStorage.Extensions;
using StangaNetLib.EncryptedStorage.Settings;

namespace StangaNetLib.EncryptedStorage.Tests;

public sealed class EncryptedBlobStorageEdgeCaseTests : IDisposable
{
    private const string Container = "encrypted";
    private readonly string _root;

    public EncryptedBlobStorageEdgeCaseTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "sn-enc-edge-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private IEncryptedBlobStorage CreateStore(string passphrase = "edge-case-passphrase")
    {
        var services = new ServiceCollection();
        services.AddStangaNetLibEncryptedStorage(_root, passphrase, Container);
        return services.BuildServiceProvider().GetRequiredService<IEncryptedBlobStorage>();
    }

    private static async Task<Result<Models.EncryptedBlobUploadResult>> UploadTextAsync(
        IEncryptedBlobStorage store, string text, string contentType = "text/plain", string? id = null)
    {
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return await store.UploadAsync(input, contentType, id);
    }

    private static async Task<byte[]> ReadAllAsync(Stream stream)
    {
        await using (stream)
        {
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            return buffer.ToArray();
        }
    }

    private string BlobFilePath(string blobId) => Path.Combine(_root, Container, blobId);

    [Fact]
    public async Task Upload_WithoutBlobId_ShouldGenerateHexGuid()
    {
        var store = CreateStore();

        var upload = await UploadTextAsync(store, "payload");

        upload.IsSuccess.Should().BeTrue();
        upload.Value!.BlobId.Should().MatchRegex("^[0-9a-f]{32}$");
        (await store.ExistsAsync(upload.Value.BlobId)).Should().BeTrue();
    }

    [Fact]
    public async Task Upload_WithPaddedBlobId_ShouldTrimIt()
    {
        var store = CreateStore();

        var upload = await UploadTextAsync(store, "payload", id: "  padded  ");

        upload.Value!.BlobId.Should().Be("padded");
        (await store.ExistsAsync("padded")).Should().BeTrue();
    }

    [Fact]
    public async Task Upload_TwoBlobsWithoutId_ShouldGetDistinctIds()
    {
        var store = CreateStore();

        var first = await UploadTextAsync(store, "a");
        var second = await UploadTextAsync(store, "a");

        first.Value!.BlobId.Should().NotBe(second.Value!.BlobId);
    }

    [Fact]
    public async Task Upload_ShouldStoreCiphertextOnDisk_NotPlaintext()
    {
        var store = CreateStore();
        const string secret = "PLAINTEXT-MUST-NOT-HIT-DISK";

        await UploadTextAsync(store, secret, id: "disk");

        var onDisk = await File.ReadAllBytesAsync(BlobFilePath("disk"));
        Encoding.UTF8.GetString(onDisk).Should().NotContain(secret);
        Encoding.ASCII.GetString(onDisk, 0, 4).Should().Be("SNEN");
    }

    [Fact]
    public async Task Upload_SamePlaintextTwice_ShouldProduceDifferentCiphertext()
    {
        var store = CreateStore();

        await UploadTextAsync(store, "same", id: "one");
        await UploadTextAsync(store, "same", id: "two");

        var a = await File.ReadAllBytesAsync(BlobFilePath("one"));
        var b = await File.ReadAllBytesAsync(BlobFilePath("two"));
        a.Should().NotEqual(b, "salt and nonce must be random per envelope");
    }

    [Fact]
    public async Task Upload_EmptyContent_ShouldRoundTrip()
    {
        var store = CreateStore();
        await using (var empty = new MemoryStream())
        {
            (await store.UploadAsync(empty, "application/octet-stream", "empty")).IsSuccess.Should().BeTrue();
        }

        var download = await store.DownloadAsync("empty");

        download.IsSuccess.Should().BeTrue();
        download.Value!.PlaintextSizeBytes.Should().Be(0);
        (await ReadAllAsync(download.Value.Content)).Should().BeEmpty();
    }

    [Fact]
    public async Task Upload_LargeBinaryContent_ShouldRoundTrip()
    {
        var store = CreateStore();
        var payload = new byte[256 * 1024];
        new Random(42).NextBytes(payload);
        await using (var input = new MemoryStream(payload))
        {
            (await store.UploadAsync(input, "application/octet-stream", "big")).IsSuccess.Should().BeTrue();
        }

        var download = await store.DownloadAsync("big");

        download.Value!.PlaintextSizeBytes.Should().Be(payload.Length);
        (await ReadAllAsync(download.Value.Content)).Should().Equal(payload);
    }

    [Fact]
    public async Task Upload_OverwriteSameId_ShouldReturnLatestContent()
    {
        var store = CreateStore();

        await UploadTextAsync(store, "v1", id: "doc");
        await UploadTextAsync(store, "v2", id: "doc");

        var download = await store.DownloadAsync("doc");
        Encoding.UTF8.GetString(await ReadAllAsync(download.Value!.Content)).Should().Be("v2");
    }

    [Fact]
    public async Task Download_ShouldPreserveOriginalContentType()
    {
        var store = CreateStore();
        await UploadTextAsync(store, "png-bytes", "image/png", "pic");

        var download = await store.DownloadAsync("pic");

        download.Value!.ContentType.Should().Be("image/png");
        download.Value.BlobId.Should().Be("pic");
        await download.Value.Content.DisposeAsync();
    }

    [Fact]
    public async Task Download_Missing_ShouldReturnNotFound()
    {
        var store = CreateStore();

        var download = await store.DownloadAsync("does-not-exist");

        download.IsFailure.Should().BeTrue();
        download.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Download_BlankId_ShouldFailValidation(string blobId)
    {
        var download = await CreateStore().DownloadAsync(blobId);

        download.IsFailure.Should().BeTrue();
        download.Error.Code.Should().Be("Validation.BlobId");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Delete_BlankId_ShouldFailValidation(string blobId)
    {
        var delete = await CreateStore().DeleteAsync(blobId);

        delete.IsFailure.Should().BeTrue();
        delete.Error.Code.Should().Be("Validation.BlobId");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Exists_BlankId_ShouldBeFalse(string blobId)
    {
        (await CreateStore().ExistsAsync(blobId)).Should().BeFalse();
    }

    [Fact]
    public async Task Verify_Missing_ShouldFailWithNotFound()
    {
        var verify = await CreateStore().VerifyAsync("ghost");

        verify.IsFailure.Should().BeTrue();
        verify.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Download_TamperedCiphertext_ShouldFailIntegrity()
    {
        var store = CreateStore();
        await UploadTextAsync(store, "integrity-protected", id: "t");

        var path = BlobFilePath("t");
        var bytes = await File.ReadAllBytesAsync(path);
        bytes[^1] ^= 0xFF;
        await File.WriteAllBytesAsync(path, bytes);

        var download = await store.DownloadAsync("t");
        download.IsFailure.Should().BeTrue();
        download.Error.Code.Should().Be("Validation.Integrity");
        (await store.VerifyAsync("t")).IsFailure.Should().BeTrue();
    }

    [Fact]
    public async Task Download_TruncatedEnvelope_ShouldFailIntegrity()
    {
        var store = CreateStore();
        await UploadTextAsync(store, "will-be-truncated", id: "short");

        await File.WriteAllBytesAsync(BlobFilePath("short"), "SNEN"u8.ToArray());

        var download = await store.DownloadAsync("short");
        download.IsFailure.Should().BeTrue();
        download.Error.Code.Should().Be("Validation.Integrity");
    }

    [Fact]
    public async Task Download_WrongPassphrase_ShouldFailIntegrity()
    {
        await UploadTextAsync(CreateStore("right-one"), "data", id: "p");

        var download = await CreateStore("wrong-one").DownloadAsync("p");

        download.IsFailure.Should().BeTrue();
        download.Error.Code.Should().Be("Validation.Integrity");
    }

    [Fact]
    public async Task Upload_NullContent_ShouldThrow()
    {
        var act = () => CreateStore().UploadAsync(null!, "text/plain");

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Upload_BlankContentType_ShouldThrow(string contentType)
    {
        await using var input = new MemoryStream([1]);
        var act = () => CreateStore().UploadAsync(input, contentType);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public void Resolve_WithEmptyPassphrase_ShouldFailOptionsValidation()
    {
        var services = new ServiceCollection();
        services.AddStangaNetLibEncryptedStorage(_root, string.Empty);
        var sp = services.BuildServiceProvider();

        var act = () => sp.GetRequiredService<IEncryptedBlobStorage>();

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public async Task ConfigurationOverload_ShouldBindSettingsAndRoundTrip()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["EncryptedStorageSettings:RootPath"] = _root,
                ["EncryptedStorageSettings:ContainerName"] = "from-config",
                ["EncryptedStorageSettings:Passphrase"] = "config-passphrase"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddStangaNetLibEncryptedStorage(configuration);
        var sp = services.BuildServiceProvider();

        sp.GetRequiredService<IOptions<EncryptedStorageSettings>>().Value.ContainerName.Should().Be("from-config");

        var store = sp.GetRequiredService<IEncryptedBlobStorage>();
        await UploadTextAsync(store, "configured", id: "cfg");
        File.Exists(Path.Combine(_root, "from-config", "cfg")).Should().BeTrue();

        var download = await store.DownloadAsync("cfg");
        Encoding.UTF8.GetString(await ReadAllAsync(download.Value!.Content)).Should().Be("configured");
    }

    [Theory]
    [InlineData("", "c", "p", "RootPath")]
    [InlineData("r", "", "p", "ContainerName")]
    [InlineData("r", "c", "", "Passphrase")]
    public void SettingsValidator_ShouldRejectBlankValues(string root, string container, string passphrase, string field)
    {
        var settings = new EncryptedStorageSettings { RootPath = root, ContainerName = container, Passphrase = passphrase };

        var result = new EncryptedStorageSettingsValidator().Validate(null, settings);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain(field);
    }

    [Fact]
    public void SettingsValidator_ShouldAcceptCompleteSettings()
    {
        var settings = new EncryptedStorageSettings { RootPath = "r", ContainerName = "c", Passphrase = "p" };

        new EncryptedStorageSettingsValidator().Validate(null, settings).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Settings_ShouldHaveDocumentedDefaults()
    {
        var settings = new EncryptedStorageSettings();

        EncryptedStorageSettings.SectionName.Should().Be("EncryptedStorageSettings");
        settings.RootPath.Should().Be("wwwroot/encrypted-storage");
        settings.ContainerName.Should().Be("encrypted");
        settings.Passphrase.Should().BeEmpty();
    }
}
