# Contributing

Thanks for helping out. This guide covers how to get set up, how to shape a change, and how
to name branches and pull requests so the release notes sort themselves out.

For the architecture, table rules and coding conventions, read [AGENTS.md](AGENTS.md) first.
It applies to people and AI agents alike.

## Getting set up

You need the .NET 11 SDK (`dotnet --version` should print 11.0.x). Nothing else: there is no
npm or other front-end tooling.

```bash
dotnet build                                   # warnings fail the build
dotnet test
dotnet watch --project src/PlanningPoker.Web   # http://localhost:5066 with hot reload
```

If you change anything in `infra/`, also run:

```bash
az bicep build --file infra/main.bicep
az bicep lint --file infra/main.bicep
```

## Making a change

1. Open an issue first for anything bigger than a small fix, so we can agree on the approach.
2. Branch from `main` using one of the [branch prefixes](#branch-names) below.
3. Keep the change small and focused. Rules belong in `PlanningPoker.Core` with unit tests;
   Razor components stay thin.
4. Make sure `dotnet build` and `dotnet test` pass with no warnings.
5. Open a pull request into `main` and fill in the template (why, what changed, and the
   checklist). The **Pull request** workflow builds, tests and validates
   the Bicep templates; it must pass before merging.

To change the default avatar art or add an avatar pack, see
[tools/avatars/README.md](tools/avatars/README.md).

Please don't add NuGet packages, JavaScript, CSS frameworks or CDN links without discussing
it in an issue first (see "Dependency rules" in AGENTS.md). Never commit secrets.

## How release notes work

[Release Drafter](https://github.com/release-drafter/release-drafter) keeps a draft GitHub
release up to date. Every pull request merged into `main` is added to it as a line, using the
pull request's **title**, in a section chosen by its **labels**. The labels also decide the
next version number. The maintainer reviews and publishes the draft, which creates the tag.

So two things matter on every pull request:

- **The title** is what readers of the release notes see. Write it as a short, plain
  description of the change, for example "Show the average to one decimal place".
- **The labels** put it in the right section. Most are added for you (see below), and you can
  always add or fix them by hand before merging.

### Branch names

Name your branch with one of these prefixes and the matching label is added automatically
when the pull request is opened:

| Branch prefix | Label added | Release notes section |
| --- | --- | --- |
| `feature/…` or `feat/…` | `feature` | 🚀 Features |
| `fix/…`, `bugfix/…` or `hotfix/…` | `bug` | 🐛 Bug fixes |
| `dependabot/…` (Dependabot only) | `dependencies` | ⬆️ Dependencies |

Use lowercase words separated by hyphens after the prefix, for example
`feature/hide-idle-seats` or `fix/reveal-button-focus`. Branches with any other prefix work
fine, but get no label from their name.

### Pull request titles

As an alternative to the branch prefix, start the title with a
[Conventional Commits](https://www.conventionalcommits.org/) type. A scope in brackets and
`!` are allowed (`fix(lobby): …`, `feat!: …`), and case does not matter.

| Title starts with | Label added | Release notes section |
| --- | --- | --- |
| `feat:` | `feature` | 🚀 Features |
| `fix:` | `bug` | 🐛 Bug fixes |
| `chore:`, `refactor:`, `test:`, `ci:` or `build:` | `chore` | 🧰 Maintenance |

The prefix stays in the release notes line, so keep the rest of the title readable, for
example "feat: Show a timer while cards are face down".

### Changed files

Labels are also added from the files a pull request touches:

| Files changed | Label added | Release notes section |
| --- | --- | --- |
| Any `*.md` file, or anything in `docs/` | `documentation` | 📝 Documentation |
| Anything in `infra/` or `.github/` | `infrastructure` | 🏗️ Infrastructure |
| `Directory.Packages.props` or `global.json` | `dependencies` | ⬆️ Dependencies |

A pull request can end up with several labels. It is then listed in every matching section,
so remove any label that doesn't describe the change (for example `documentation` on a
feature that also updated AGENTS.md).

### All labels

| Label | Section | Version bump |
| --- | --- | --- |
| `feature` or `enhancement` | 🚀 Features | minor |
| `bug`, `fix` or `bugfix` | 🐛 Bug fixes | patch |
| `infrastructure` | 🏗️ Infrastructure | patch |
| `documentation` | 📝 Documentation | patch |
| `dependencies` | ⬆️ Dependencies | patch |
| `chore` | 🧰 Maintenance | patch |
| `major` | (no section of its own) | **major** |
| `minor` | (no section of its own) | minor |
| `skip-changelog` | left out of the release notes | none |

Versions follow [Semantic Versioning](https://semver.org/) and are tagged `vX.Y.Z`. The
draft's version is the biggest bump among the pull requests merged since the last release.
A pull request with no section label still appears, in a list above the sections, and counts as a patch.

**Breaking changes are never detected automatically.** A `!` in the title does not add the
`major` label; add it by hand when a change breaks existing tables, links or settings.

Use `skip-changelog` for changes nobody using the site would notice, such as fixing a typo in
a comment or tweaking a workflow's wording.

## Reviews

Every pull request needs a passing build and a review before it is merged. Small pull
requests are reviewed fastest; if yours is growing large, consider splitting it.
