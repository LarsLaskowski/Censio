# Tasks: Finalise the release workflow and release notes

Plan: [plan.md](plan.md)

One group, no new API, so no skeleton row; steps 4 and 5 are not applicable (plan, *Verification without tests*).

| # | Group | Task | Files | Criteria | Depends on | Owner | Done |
| - | ----- | ---- | ----- | -------- | ---------- | ----- | ---- |
| 1 | G1 | Commands `zip-digest` and `notes`, `form` kind `repository`, usage comment (plan, *Approach*) | `.github/scripts/release-check.sh` | AC1, AC2, AC3, AC5 | — | Dev | [x] |
| 2 | G1 | New cases before any build or Docker step (plan, *Approach*, *Test cases*); header comment | `.github/scripts/release-check-test.sh` | AC1, AC2, AC3, AC5 | 1 | Dev | [x] |
| 3 | G1 | `companion-publish` step `Check the attached ZIP` and output `zip-digest`; job `notes`; `promote` needs `notes`; header comment | `.github/workflows/release.yml` | AC1, AC2, AC3 | 1 | Dev | [x] |
| 4 | G1 | Categories *Documentation* and *Dependencies* before *Other changes*; header comment | `.github/release.yml` | AC4 | — | Dev | [x] |
| 5 | G1 | Documentation updates of the plan, against the green code: CONTRIBUTING (labels, release steps, job `notes`), README and user guide in English and German (checks, "Updating from 0.5.0"), ARCHITECTURE, both area documents | `docs/CONTRIBUTING.md`, `README.md`, `docs/USER_GUIDE.md`, `docs/ARCHITECTURE.md`, `docs/areas/companion.md`, `docs/areas/server.md` | AC4, AC5, AC6 | 1, 2, 3, 4 | Dev | [x] |
| 6 | PM | Confirm the labels *Draft a new release*, *Release label* / *Pre-release*, *Generate release notes* on GitHub's release page before step 9 | — | AC6 | 5 | Product Manager | [x] |
