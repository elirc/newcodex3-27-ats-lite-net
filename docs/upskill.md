# ATS Lite Upskill Notes

## Core patterns

- Public application endpoints should expose less than recruiter endpoints.
- Resume uploads need metadata, storage keys, and virus scan status.
- Interview conflict detection is an interval overlap query.
- Structured feedback should be attached to a specific interview.
- Email templates need allowlisted variables and audit logs.

## Production checklist

- Authorize recruiter, interviewer, and candidate actions separately.
- Do not expose resumes until scans pass.
- Store calendar times in UTC with timezone context for display.
- Keep pipeline transitions auditable.
- Queue outbound emails and store rendered snapshots.

## Interview prompts

- How do you detect overlapping interviews?
- What happens while a resume scan is pending?
- How would you model interviewer-only feedback?
- Why should email templates have a limited variable set?
