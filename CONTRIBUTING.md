# How to contribute

Feel free to open an issue or submit pull requests with code changes.

## Commit rules

GitHub Actions runs the test suite for pull requests and changes to `master`. Changes pushed to a version branch publish packages and create a draft GitHub release:

* Preview branches use the `preview/x.y.z` format.
* Release branches use the `release/x.y.z` format. Conventional commits are used to calculate the next package version on these branches.
* The workflow publishes NuGet packages and creates a draft release with automatically generated release notes. Maintainers can review and publish the draft on GitHub.
* Configure the `NUGET_API_KEY` repository secret before enabling NuGet publishing. The workflow uses the built-in GitHub token to create the draft release.
* Configure `SONAR_TOKEN` to run SonarCloud analysis; tests still run when that optional secret is absent.

## Coding conventions

The project follows the [coding guidelines](https://github.com/aspnet/AspNetCore/wiki/Engineering-guidelines#coding-guidelines) as described in [AspNetCore Engineering guidelines](https://github.com/aspnet/AspNetCore/wiki/Engineering-guidelines#coding-guidelines)

## Code of conduct

Read [Contributor Covenant Code of Conduct](CODE_OF_CONDUCT.md)
