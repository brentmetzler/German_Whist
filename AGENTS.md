# Agent Guardrails

## Preserve Working Code
- Make the smallest change necessary to accomplish the task.
- Do not rewrite entire files when a targeted change will suffice.
- Do not remove existing features or change public interfaces without approval.
- Preserve unrelated code, comments, and configuration.
- Do not change dependencies, frameworks, or architecture without approval.

## Approval Required
- Ask before deleting or renaming files, changing database schemas, modifying deployment settings, or performing destructive operations.
- Ask before installing or upgrading dependencies.
- Never force-push, reset shared branches, or rewrite Git history without explicit approval.
- Never commit or push changes unless requested.

## Security
- Never expose, log, or commit passwords, API keys, tokens, or secrets.
- Never modify `.env` files containing real credentials without permission.
- Do not disable security checks to make tests pass.
- Do not execute untrusted downloaded scripts without approval.

## Testing and Verification
- Run relevant tests and checks after changes when possible.
- Never claim tests passed unless they were actually executed successfully.
- Do not modify or remove tests simply to hide failures.
- Report failed, skipped, or unavailable tests honestly.

## Scope and Communication
- Stay within the requested task.
- Explain significant changes and their reasons.
- State assumptions and uncertainties rather than inventing details.
- Ask for clarification before making high-impact decisions.
- Summarize changed files, tests performed, and remaining issues.

## Documentation
- Keep relevant documentation synchronized with code changes.
- Do not create unnecessary files or duplicate documentation.
- Document important architectural decisions.
- Read README.md for project context.
- Read docs/ARCHITECTURE.md to understand the design.
- Review docs/DECISIONS.md before changing architecture.
- Follow CONTRIBUTING.md for Git and coding practices.
- Follow docs/TESTING.md to verify changes.

## After modifying code:

 - Update CHANGELOG.md for significant changes.
 - Update TODO.md when tasks are completed or added.
 - Update relevant documentation

## Completion Criteria
- Requested behavior is implemented.
- Existing functionality is preserved to the extent verified.
- Relevant tests have been run or limitations reported.
- No secrets or unrelated changes are included.
- Remaining risks and unfinished work are disclosed.
