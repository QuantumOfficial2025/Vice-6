# Vice 6 releases

For each approved Vice 6 or Quantum release, publish the reviewed source, a new tag, installer, versioned Quantum ZIP and SHA256SUMS.txt to QuantumOfficial2025/Vice-6. Never replace a published tag. Never publish user data, game files, logs, build tools, saves, secrets or unreviewed files.

1. Bump the three-part launcher version everywhere, including package and release scripts, even for a runtime-only release. For Quantum changes update NOTICE.txt and regenerate Quantum-source.zip from reviewed Rust source with its Cargo lockfile, build inputs and licenses. Keep the upstream revision and change list accurate.
2. Update README.md and the screenshots, preserving the community attribution. Use a clean repository checkout. Review the explicit file list in release.ps1 and any changes to third-party content. Never stage the entire local workspace.
3. Run ./release.ps1 with PowerShell 7.4+ for a local build. For a release, use ./release.ps1 -Publish with authenticated Git and GitHub CLI on main. This rebuilds both parts, tests, commits the listed files, pushes and publishes the three assets. Check the published hashes and download links. If using Chrome instead, upload the same approved files and assets through GitHub.
4. Only run ./trial.ps1 on an isolated Windows test account without an existing Vice 6 installation. It installs, checks custom paths and shortcuts, repairs and uninstalls the test build.
