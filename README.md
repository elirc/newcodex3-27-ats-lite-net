# 27. Applicant Tracking System (.NET + React)

ASP.NET Core and React TypeScript clone for job postings, public applications, resume upload, pipeline stages, interview scheduling, structured feedback, and email templates.

## What is inside

- Minimal API for jobs, applications, resume scan hooks, stage movement, interview conflict detection, feedback, and templated email rendering.
- React recruiter dashboard showing pipeline columns and interview scheduling state.
- Docs covering multi-actor workflows, calendar logic, file scan hooks, and email templates.

## Production architecture

- Keep public applications separate from recruiter-only workflow endpoints.
- Store resume metadata and virus scan status before exposing files.
- Detect interview conflicts with interval overlap queries.
- Render email templates server-side with an allowlisted variable model.
