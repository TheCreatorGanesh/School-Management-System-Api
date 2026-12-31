# CI/CD & GitHub Actions Configuration

All GitHub Actions workflows in `.github/workflows/` are **100% configuration-driven**—no settings are hardcoded in workflow YAML. Every value is read from **GitHub Repository Variables** (`${{ vars.* }}`).

---

## 📋 Workflows Overview

| Workflow | File | Triggers | Purpose |
| :--- | :--- | :--- | :--- |
| **PR Validation & Code Coverage** | `pr-validation.yml` | PR to `main`, manual | Restores, builds, runs unit tests with coverage, enforces minimum threshold, and uploads HTML coverage report |
| **API Integration Tests** | `ci-integration-tests.yml` | PR to `main`, push to `main`, manual | Starts `postgres:17-alpine` & `SchoolAdmissions.API` (or targets `dev`/`stg` via `workflow_dispatch`), runs black-box integration tests, and uploads `.trx` results |
| **Code Formatting** | `code-formatting.yml` | PR to `main`, push to `main`, manual | Enforces `dotnet format --verify-no-changes` |
| **Security & Compliance** | `security.yml` | PR to `main`, push to `main`, weekly cron, manual | Runs Gitleaks secret scanning, NuGet CVE audit, and CodeQL SAST analysis |
| **Periodic Library Update** | `dependency-update.yml` | Weekly cron, manual | Upgrades NuGet dependencies via `dotnet-outdated`, runs tests, and opens an automated PR |
| **Release Drafter** | `release-drafter.yml` | PR, push to `main`, manual | Auto-labels PRs and maintains a Draft GitHub Release with categorized changelog notes |

---

## ⚙️ Required GitHub Repository Variables

Add these under **GitHub Repository → Settings → Secrets and variables → Actions → Variables** (**Repository variables** tab).

### 1. Shared (.NET & Runner)

| Variable | Value | Used By |
| :--- | :--- | :--- |
| `RUNNER_OS` | `ubuntu-latest` | All workflows |
| `DOTNET_VERSION` | `10.0.x` | All workflows |
| `SOLUTION_FILE` | `api/SchoolAdmissions.slnx` | All workflows |
| `BUILD_CONFIGURATION` | `Release` | `pr-validation`, `security`, `dependency-update` |
| `UNIT_TEST_PROJECT` | `api/tests/SchoolAdmissions.UnitTests/SchoolAdmissions.UnitTests.csproj` | `pr-validation`, `dependency-update` |

### 2. PR Validation & Coverage (`pr-validation.yml`)

| Variable | Value | Description |
| :--- | :--- | :--- |
| `COVERLET_SETTINGS` | `api/coverlet.runsettings` | Coverlet runsettings file |
| `TEST_RESULTS_DIR` | `./TestResults` | Directory for `.trx` and coverage output |
| `COVERAGE_FILE_NAME` | `coverage.cobertura.xml` | Cobertura coverage report filename |
| `COVERAGE_REPORT_DIR` | `./CoverageReport` | Output directory for ReportGenerator HTML/JSON reports |
| `COVERAGE_ASSEMBLY_FILTERS` | `+SchoolAdmissions.*` | ReportGenerator assembly filter |
| `COVERAGE_CLASS_FILTERS` | `-Microsoft.AspNetCore.OpenApi.Generated.*` | ReportGenerator class filter |
| `COVERAGE_THRESHOLD` | `90` | Minimum required line coverage percentage |
| `COVERAGE_ARTIFACT_NAME` | `code-coverage-report` | Uploaded workflow artifact name |
| `ARTIFACT_RETENTION_DAYS` | `14` | Artifact retention period (days) |

### 3. Code Formatting (`code-formatting.yml`)

| Variable | Value | Description |
| :--- | :--- | :--- |
| `FORMAT_VERBOSITY` | `diagnostic` | `dotnet format` output verbosity |

### 4. Security & Compliance (`security.yml`)

| Variable | Value | Description |
| :--- | :--- | :--- |
| `CODEQL_LANGUAGES` | `csharp` | CodeQL target language(s) |
| `CODEQL_CATEGORY` | `/language:csharp` | CodeQL SARIF analysis category |

### 5. Periodic Library Update (`dependency-update.yml`)

| Variable | Value | Description |
| :--- | :--- | :--- |
| `DEPENDENCY_UPDATE_BRANCH` | `chore/update-nuget-dependencies` | Branch name for automated dependency update PRs |
| `DEPENDENCY_UPDATE_COMMIT_MESSAGE` | `chore(deps): periodic NuGet packages update` | Commit message for automated dependency update PRs |
| `DEPENDENCY_UPDATE_TITLE` | `chore(deps): periodic NuGet packages update` | PR title for automated dependency update PRs |

### 6. Release Drafter (`release-drafter.yml`)

| Variable | Value | Description |
| :--- | :--- | :--- |
| `RELEASE_DRAFTER_CONFIG` | `release-drafter.yml` | Config filename inside `.github/` |

### 7. API Integration Tests (`ci-integration-tests.yml`)

| Variable | Value | Description |
| :--- | :--- | :--- |
| `INTEGRATION_API_PROJECT` | `api/src/SchoolAdmissions.API/SchoolAdmissions.API.csproj` | API `.csproj` path started for local PR/`main` runs |
| `INTEGRATION_TEST_PROJECT` | `api/tests/SchoolAdmissions.IntegrationTests/SchoolAdmissions.IntegrationTests.csproj` | Integration test `.csproj` path |
| `INTEGRATION_TEST_RESULTS_DIR` | `./IntegrationTestResults` | Directory for `.trx` integration test output |
| `INTEGRATION_TRX_LOG_FILE` | `integration-tests.trx` | TRX test report filename |
| `INTEGRATION_TEST_ARTIFACT_NAME` | `integration-test-results` | Uploaded workflow artifact name |
| `INTEGRATION_API_PORT` | `8080` | Local API port used during CI runs |
| `INTEGRATION_POSTGRES_DB` | `SchoolManagement` | PostgreSQL database name for `postgres:17-alpine` |
| `INTEGRATION_POSTGRES_USER` | `postgres` | PostgreSQL username for `postgres:17-alpine` |
| `INTEGRATION_DEV_API_URL` | `https://...` | Optional base URL for `workflow_dispatch` `dev` target |
| `INTEGRATION_STG_API_URL` | `https://...` | Optional base URL for `workflow_dispatch` `stg` target |

#### Optional Repository Secrets (`ci-integration-tests.yml`)

| Secret | Description |
| :--- | :--- |
| `INTEGRATION_POSTGRES_PASSWORD` | PostgreSQL password for local CI service container (defaults to `postgres` if unset) |
| `JWT_KEY` | JWT signing key for `SchoolAdmissions.API` during local CI runs (defaults to a CI test key if unset) |

---

## 🚀 Quick CLI Setup

To provision all 21 Repository Variables via GitHub CLI (`gh`):

```bash
gh variable set RUNNER_OS --body "ubuntu-latest"
gh variable set DOTNET_VERSION --body "10.0.x"
gh variable set SOLUTION_FILE --body "api/SchoolAdmissions.slnx"
gh variable set BUILD_CONFIGURATION --body "Release"
gh variable set UNIT_TEST_PROJECT --body "api/tests/SchoolAdmissions.UnitTests/SchoolAdmissions.UnitTests.csproj"
gh variable set COVERLET_SETTINGS --body "api/coverlet.runsettings"
gh variable set TEST_RESULTS_DIR --body "./TestResults"
gh variable set COVERAGE_FILE_NAME --body "coverage.cobertura.xml"
gh variable set COVERAGE_REPORT_DIR --body "./CoverageReport"
gh variable set COVERAGE_ASSEMBLY_FILTERS --body "+SchoolAdmissions.*"
gh variable set COVERAGE_CLASS_FILTERS --body "-Microsoft.AspNetCore.OpenApi.Generated.*"
gh variable set COVERAGE_THRESHOLD --body "90"
gh variable set COVERAGE_ARTIFACT_NAME --body "code-coverage-report"
gh variable set ARTIFACT_RETENTION_DAYS --body "14"
gh variable set FORMAT_VERBOSITY --body "diagnostic"
gh variable set CODEQL_LANGUAGES --body "csharp"
gh variable set CODEQL_CATEGORY --body "/language:csharp"
gh variable set DEPENDENCY_UPDATE_BRANCH --body "chore/update-nuget-dependencies"
gh variable set DEPENDENCY_UPDATE_COMMIT_MESSAGE --body "chore(deps): periodic NuGet packages update"
gh variable set DEPENDENCY_UPDATE_TITLE --body "chore(deps): periodic NuGet packages update"
gh variable set RELEASE_DRAFTER_CONFIG --body "release-drafter.yml"
```
