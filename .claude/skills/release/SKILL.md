---
name: release
description: Release a new version of CommonLogging.Mel (Common.Logging project) and/or JSimpleFormatter to NuGet.org by creating and pushing a MinVer git tag, which triggers the GitHub Actions release workflow. Optionally takes which version part to bump (major, minor, patch).
argument-hint: "[common-logging | jsimple-formatter | all] [major | minor | patch]"
disable-model-invocation: true
---

# Release CommonLogging.Mel / JSimpleFormatter

Versions are **not** stored in the .csproj files. MinVer computes them from git tags, and
pushing a tag starts the matching workflow, which packs and pushes to NuGet.org:

| Argument            | Project                                     | Tag prefix            | Workflow                                     | Paths that count as changes                                  |
|---------------------|---------------------------------------------|-----------------------|----------------------------------------------|--------------------------------------------------------------|
| `common-logging`    | `Common.Logging/Common.Logging.csproj` → package `CommonLogging.Mel` | `common-logging-v`    | `.github/workflows/release-common-logging.yml`    | `Common.Logging/`, `docs/common-logging.md`, `Directory.Build.props`    |
| `jsimple-formatter` | `JSimpleFormatter/JSimpleFormatter.csproj` → package `JSimpleFormatter` | `jsimple-formatter-v` | `.github/workflows/release-jsimple-formatter.yml` | `JSimpleFormatter/`, `docs/jsimple-formatter.md`, `Directory.Build.props` |

So releasing CommonLogging.Mel 1.3.0 means: tag `common-logging-v1.3.0` on the commit, push the tag.

## 1. Parse the arguments

`$ARGUMENTS` may hold, in any order and case-insensitively:

- **Package** (optional): `common-logging` (also `cl`, `commonlogging`, `CommonLogging.Mel`, `Common.Logging`),
  `jsimple-formatter` (also `jsf`, `jsimple`, `JSimpleFormatter`), or `all` (both).
  If none is given, release every package that has changes since its last tag (step 3) and
  say which ones that is; if neither has changes, stop and say so.
- **Bump** (optional): `major`, `minor` or `patch`. Default: `patch`.

Anything else is an error: say what was not understood, show the argument hint, and stop.

## 2. Preflight checks (stop on the first failure and explain it)

Run from the repository root.

1. Tracked files are clean: `git status --porcelain --untracked-files=no` prints nothing.
   (Untracked `bin/`, `obj/` and similar are fine.)
2. A remote `origin` exists: `git remote get-url origin`.
3. Fetch the latest tags and branches: `git fetch origin --tags`.
4. HEAD is already on the remote, so the tag does not point at an unpushed commit:
   `git branch -r --contains HEAD` prints at least one branch. If not, tell the user to push
   their branch first (do not push it yourself without asking).
5. Note the current branch (`git branch --show-current`). If it is not the default branch
   (`git symbolic-ref --short refs/remotes/origin/HEAD`, falling back to `main`/`master`),
   warn and ask whether to release from it anyway.

## 3. Work out the next version, per package

For each selected package, with `PREFIX` from the table:

1. Latest **stable** release tag (ignore pre-release tags, i.e. ones with `-` after the version):
   ```
   git tag --list "PREFIX*" --sort=-v:refname
   ```
   Take the first tag whose version part matches `^\d+\.\d+\.\d+$`.
2. Next version:
   - No tag yet → first release, `1.0.0` (the projects set `MinVerMinimumMajorMinor` 1.0),
     whatever bump was asked for; mention that.
   - Otherwise from `X.Y.Z`: `major` → `(X+1).0.0`, `minor` → `X.(Y+1).0`, `patch` → `X.Y.(Z+1)`.
3. The new tag `PREFIX<version>` must not exist yet, locally or on origin
   (`git ls-remote --tags origin "PREFIX<version>"`). If it does, stop.
4. Changes since the last tag, limited to the package's paths from the table:
   ```
   git log --oneline <last-tag>..HEAD -- <paths>
   ```
   (all of `git log --oneline -- <paths>` for a first release). If the list is empty for a
   package the user named explicitly, warn that nothing changed and ask whether to release anyway.

## 4. Verify the build and the version MinVer will produce

For each package:

1. Create the annotated tag locally:
   ```
   git tag -a PREFIX<version> -m "<PackageId> <version>"
   ```
2. Pack into a scratch directory (not the repo):
   ```
   dotnet pack <project> -c Release -o <scratch>/release-<PackageId>
   ```
3. Check `<scratch>/release-<PackageId>/<PackageId>.<version>.nupkg` exists. If the build fails or
   the version differs, delete the local tag (`git tag -d PREFIX<version>`), show the error, and stop.

## 5. Confirm, then push

Pushing a tag publishes to NuGet.org, and a NuGet.org version can be unlisted but never deleted
or reused. So before pushing, show a summary and ask for an explicit yes (AskUserQuestion):

- per package: package id, previous version → new version, tag name, commit (`git rev-parse --short HEAD`)
- the commits from step 3.4

If the user declines, delete the local tags (`git tag -d ...`) and stop.

On yes, push each tag on its own (never `git push --tags`, which would push every local tag):
```
git push origin PREFIX<version>
```

## 6. Report

- Tags pushed, and the versions that will appear on NuGet.org
  (`https://www.nuget.org/packages/<PackageId>/<version>`; indexing takes a few minutes).
- If `gh` is available, link the started run:
  `gh run list --workflow <workflow file name> --limit 1`.
  Do not poll it; the user can watch it in GitHub Actions.
- Reminder, first release of a package only: publishing uses NuGet.org Trusted Publishing.
  It needs the `NUGET_USER` repository secret (nuget.org user name) and, on nuget.org, a
  Trusted Publishing policy for owner `robsosno`, repository `CommonLogging.Mel` and that
  package's workflow file. Without them the "Log in to NuGet.org" step fails.
