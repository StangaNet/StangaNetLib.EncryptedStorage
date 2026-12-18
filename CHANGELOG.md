# Changelog

All notable changes to **StangaNetLib.EncryptedStorage** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]


## [2.0.0] - 2026-12-18

### Removed
- **Breaking:** drop the `net8.0` and `net9.0` target frameworks — .NET 8 and .NET 9 reached end of support on 2026-11-10. Projects on .NET 8/9 can keep using 1.0.1; the 1.x line is deprecated and receives no further updates.

### Changed
- Target `net10.0` and `net11.0`; build with .NET SDK 11. No public API changes.
- Update dependencies: `Microsoft.Extensions.Configuration.Abstractions` 8.0.0 → 10.0.16, `Microsoft.Extensions.DependencyInjection.Abstractions` 8.0.2 → 10.0.16, `Microsoft.Extensions.Options` 8.0.2 → 10.0.16, `Microsoft.Extensions.Options.ConfigurationExtensions` 8.0.0 → 10.0.16, `StangaNetLib.Core` 1.0.1 → 2.0.0, `StangaNetLib.Cryptography` 1.1.1 → 2.0.0, `StangaNetLib.Storage` 1.1.1 → 2.0.0.
- Update test dependencies.

## [1.0.1] - 2026-12-18

### Changed
- Update dependencies: `StangaNetLib.Cryptography` 1.1.0 → 1.1.1, `StangaNetLib.Storage` 1.1.0 → 1.1.1.
- Update test dependencies and align repository tooling (EditorConfig, .gitattributes, .gitignore, Directory.Build.props).

## [1.0.0] - 2026-10-23

### Added
- Initial release: `IEncryptedBlobStorage` composing Local Storage + Cryptography SNEN envelopes, DI extensions, verify-on-download integrity.

[Unreleased]: https://github.com/StangaNet/StangaNetLib.EncryptedStorage/compare/v2.0.0...HEAD
[2.0.0]: https://github.com/StangaNet/StangaNetLib.EncryptedStorage/compare/v1.0.1...v2.0.0
[1.0.1]: https://github.com/StangaNet/StangaNetLib.EncryptedStorage/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/StangaNet/StangaNetLib.EncryptedStorage/releases/tag/v1.0.0
