# Two-Developer Git Workflow & Coding Standards

## Branching Model

- `main`: Production-ready, protected branch. Releases are tagged here.
- `develop`: Integration branch where both microservices and frontend come together.
- Feature branches (branched from `develop`):
  - `feat/id/<short-desc>` — Developer 1 (Identity & Compliance)
  - `feat/fin/<short-desc>` — Developer 2 (Finance & Invoice)
  - `feat/web/<short-desc>` — Frontend features
  - `chore/infra/<short-desc>` — Docker, CI/CD, tooling
  - `fix/<scope>-<short-desc>` — Bug fixes

## Commit Convention (Conventional Commits)

Format: `<type>(<scope>): <imperative summary>`

Examples:
- `feat(identity): add RS256 JWT token issuer and refresh rotation`
- `feat(finance): implement intra-state and inter-state GST calculator`
- `feat(contracts): add InvoiceSubmittedV1 integration event`
- `fix(web): handle 401 token refresh race condition in axios interceptor`

## Pull Request Rules

1. Every PR targets `develop` (or `main` for release PRs).
2. At least **1 approving review** from the peer developer is required.
3. All unit and integration tests for the touched service(s) must pass in CI.
4. **Boundary Check:** Neither developer modifies the other service's `Domain`, `Application`, `Infrastructure`, or EF migrations.
5. Changes to `EFCP.Contracts` require both developers to review for backward compatibility.
