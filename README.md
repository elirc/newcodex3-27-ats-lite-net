# 27. Applicant Tracking System (.NET + React)

ASP.NET Core minimal API and React TypeScript twin of the ATS in [elirc/newcodex3-27-ats-lite](https://github.com/elirc/newcodex3-27-ats-lite): job postings, public applications with a resume object key, a pipeline view grouped by stage, stage moves, interview scheduling with an overlap check, structured feedback, and email template rendering.

## What is actually inside

- **One server file.** [server/Program.cs](server/Program.cs) (111 lines): nine endpoints and the model types. In-memory seed: one published job, one application in `Screen`, one technical interview two days out.
- **No packages.** [AtsLite.Api.csproj](server/AtsLite.Api.csproj) targets `net8.0` with only the Web SDK: no database, no storage, no scanner, no email provider, no authentication.
- **Resume scan status** is recorded on each application (`Pending`, `Clean`, `Infected`) but has no update path; the apply response just returns a `virus-scan:<key>` label.
- **Email** is rendered from a template string the caller sends and returned with status `email-outbox-queued`; nothing is queued or sent.
- **The React client is a static mock** of four pipeline columns and a hard-coded conflict message. It never calls the API.

## Running it

Not run for this guide. With the .NET 8 SDK, `dotnet run --project server` should start the API. The client is a standalone Vite package whose `tsconfig.json` extends `../../../tsconfig.base.json` from the parent monorepo [elirc/newcodex3](https://github.com/elirc/newcodex3).

## Production direction (not implemented here)

- Public application endpoints separated from recruiter-only workflow endpoints, with role and relationship checks.
- Resume metadata and scan status stored before files are exposed; downloads only for clean files.
- Interval-overlap conflict detection backed by the database; server-side templates with an allowlisted variable model.

[docs/upskill.md](docs/upskill.md) walks every endpoint with line references, lists verified defects, compares this twin with the TypeScript one, and gives exercises with Checks that run without `dotnet`.
