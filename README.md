# StangaNetLib.EncryptedStorage

[![.NET CI](https://github.com/StangaNet/StangaNetLib.EncryptedStorage/actions/workflows/main.yml/badge.svg)](https://github.com/StangaNet/StangaNetLib.EncryptedStorage/actions/workflows/main.yml)
![NuGet](https://img.shields.io/badge/nuget-2.0.0-blue)
![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)

Encrypted-at-rest blob storage for self-hosted apps. Composes [`StangaNetLib.Storage`](https://github.com/StangaNet/StangaNetLib.Storage) (Local) with [`StangaNetLib.Cryptography`](https://github.com/StangaNet/StangaNetLib.Cryptography) (**SNEN** AES-GCM envelopes). No outbound network is required.

## Installation

```xml
<PackageReference Include="StangaNetLib.EncryptedStorage" Version="2.0.0" />
```

## Supported frameworks

| Package version | Target frameworks | Status |
|---|---|---|
| 2.x | `net10.0`, `net11.0` | Active |
| 1.x (last: 1.0.1) | `net8.0`, `net9.0`, `net10.0` | Deprecated — no further updates, including security fixes |

.NET 8 and .NET 9 reached end of support on November 10, 2026. Projects that still target them can keep using `StangaNetLib.EncryptedStorage` 1.0.1; every new release targets .NET 10 and .NET 11 only.

## How it's built

The 1.x line of this library was written by hand. From 2.0.0, it is developed together with several AI models (cloud-hosted and locally-run), and every change is reviewed by the maintainer before a release.

The 2.x line is an experimental environment: Semantic Versioning is respected, but the library is not guaranteed for critical production use. See [AI in StangaNet development](https://github.com/StangaNet/.github/blob/main/AI.md).

## Envelope format

Ciphertext files use Cryptography **SNEN v1** (`SNEN/1`): magic, version, KDF id, salt, iterations, nonce, ciphertext, tag. Nonce/tag live inside the envelope — they are not duplicated in API metadata.

## Quick Start

```csharp
builder.Services.AddStangaNetLibEncryptedStorage(
    rootPath: "/var/app/blobs",
    passphrase: builder.Configuration["EncryptedStorageSettings:Passphrase"]!);

var store = sp.GetRequiredService<IEncryptedBlobStorage>();
await using var input = File.OpenRead("doc.pdf");
var uploaded = await store.UploadAsync(input, "application/pdf");
var verify = await store.VerifyAsync(uploaded.Value!.BlobId);
```

Exposed upload metadata includes blob id and **ciphertext** size only — never plaintext content.

## vs Storage EncryptAtRest

Storage's optional decorator decrypts transparently on download. This library exposes an explicit encrypted API (`VerifyAsync`, ciphertext size, envelope format) for apps that treat encryption as a first-class concern.

## License

Apache-2.0. See [LICENSE](./LICENSE).
