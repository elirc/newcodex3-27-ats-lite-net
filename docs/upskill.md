# ATS Lite (.NET) Upskill Notes

This is the ASP.NET Core minimal API + React twin of the TypeScript `27-ats-lite` ([elirc/newcodex3-27-ats-lite](https://github.com/elirc/newcodex3-27-ats-lite)). The whole server is [Program.cs](../server/Program.cs) (111 lines). Read it top to bottom, then use this guide. Nothing was run with `dotnet`; framework-default behaviour is marked **(verify)**.

## What Is Actually Here

- Seed ([L6-L15](../server/Program.cs#L6-L15)): `job-1` (published), `app-1` for Maya Chen with resume `resume-1` already `Clean` and stage `Screen`, and `int-1` for `u-interviewer-1` from now + 2 days + 15 h to + 16 h. Feedback starts empty.
- `JobPosting` and `Application` are classes with one settable property each (`Published`, `Stage`) so they can be mutated in place ([L83-L100](../server/Program.cs#L83-L100)); the rest are records.
- Enums: `PipelineStage` (six values, including `Rejected`), `ResumeScanStatus` (three), `InterviewKind` (three) ([L109-L111](../server/Program.cs#L109-L111)).
- No authentication, no roles, no ownership.

## Endpoint Map

| Method + path | Lines | Behavior |
| --- | --- | --- |
| `GET /api/jobs` | [L17](../server/Program.cs#L17) | All jobs, published or not |
| `POST /api/jobs` | [L18-L23](../server/Program.cs#L18-L23) | New unpublished job `job-{Count+1}` |
| `POST /api/jobs/{jobId}/publish` | [L25-L31](../server/Program.cs#L25-L31) | Sets `Published = true` |
| `POST /api/public/jobs/{jobId}/applications` | [L33-L40](../server/Program.cs#L33-L40) | Published jobs only; scan `Pending`, stage `Applied` |
| `GET /api/jobs/{jobId}/pipeline` | [L42-L43](../server/Program.cs#L42-L43) | Applications grouped by stage name |
| `POST /api/applications/{applicationId}/stage` | [L45-L51](../server/Program.cs#L45-L51) | Sets any stage |
| `POST /api/applications/{applicationId}/interviews` | [L53-L61](../server/Program.cs#L53-L61) | Overlap check per interviewer, then create |
| `POST /api/interviews/{interviewId}/feedback` | [L63-L69](../server/Program.cs#L63-L69) | Appends feedback if the interview exists |
| `POST /api/applications/{applicationId}/email` | [L71-L79](../server/Program.cs#L71-L79) | Renders a caller-supplied template, returns it |

## Trace: Apply, Schedule, Give Feedback

1. `POST /api/public/jobs/job-1/applications` with `{ "candidateName": "Noah Patel", "candidateEmail": "noah@example.com", "resumeObjectKey": "resumes/noah.pdf" }`: [L35](../server/Program.cs#L35) requires a published job; [L37](../server/Program.cs#L37) creates `app-2` with `Pending` scan and `Applied` stage; [L39](../server/Program.cs#L39) returns the application plus `scanHook = "virus-scan:resumes/noah.pdf"`. The object key is whatever the candidate sent.
2. `POST /api/applications/app-2/interviews` with `{ "interviewerId": "u-interviewer-1", "startsAt": ..., "endsAt": ..., "kind": ... }`: [L55](../server/Program.cs#L55) applies the half-open overlap predicate `request.StartsAt < item.EndsAt && request.EndsAt > item.StartsAt` to that interviewer's interviews; a match returns `409` with a plain string ([L56](../server/Program.cs#L56)). The application id in the route is not checked to exist.
3. `POST /api/interviews/int-2/feedback` with `{ "score": 4, "notes": "...", "criteria": { "systemDesign": 4 } }`: only the interview's existence is checked ([L65](../server/Program.cs#L65)); feedback is appended, so a second submission adds another entry.

## Compared With The TypeScript Twin

| Concern | TypeScript twin | This .NET twin |
| --- | --- | --- |
| Identity and roles | Header user, `admin` unless `x-interviewer` | None |
| Applicant job lookup | By slug, `OPEN` only | By id, `Published` only |
| Job listing | Public list shows `OPEN` jobs only | `GET /api/jobs` shows drafts too |
| Resume | Metadata row (name, MIME, size, key), webhook-updated scan status | Object key string plus a get-only scan status; no update path |
| Scan states | `PENDING`, `CLEAN`, `INFECTED`, `FAILED` | `Pending`, `Clean`, `Infected` |
| Pipeline read | None | `GET .../pipeline` grouped by stage name |
| Stage move | Recruiter or admin, any transition | Anyone, any transition |
| Conflict check | Same predicate as a Prisma query, plus end-after-start check | Same predicate in LINQ, no end-after-start check |
| Feedback | One per interview (upsert), interviewer-scoped | Many per interview, anyone |
| Email | Stored templates sent via Resend; JS `replaceAll` with `$` patterns | Caller-supplied template; C# `string.Replace` is literal; nothing sent |

## Findings Worth Discussing

1. **No authorization anywhere.** Every recruiter action, including the pipeline view that returns candidate names and emails ([L42-L43](../server/Program.cs#L42-L43)), is open to anyone. The TS twin at least scopes stage moves and scheduling to the job's recruiter.
2. **Scan status can never change.** `ResumeScanStatus` is a get-only property ([L97](../server/Program.cs#L97)) and no endpoint sets it, so new applications stay `Pending` forever and the seeded one stays `Clean`. There is also no `Failed` state for a scanner that returns no verdict (the TS twin has one).
3. **Inverted intervals skip the conflict check.** There is no `EndsAt > StartsAt` check. With an existing 15:00 to 16:00 interview, a request from 16:00 to 15:00 is not reported as a conflict, and zero-length interviews are accepted. Verified by porting the predicate (Exercise 3).
4. **Email templates come from the request.** [L75-L77](../server/Program.cs#L75-L77) renders whatever `Template` the caller sends, substituting an unescaped `CandidateName`. If this ever sends mail, it is an open relay for arbitrary HTML to any candidate address. `string.Replace` is at least literal, so the `$&` problem from the TS twin does not apply here (verified the difference).
5. **No existence checks on related ids.** Interviews can be created for any `applicationId` ([L58](../server/Program.cs#L58)) and any `InterviewerId`.
6. **Unlimited, anonymous feedback.** [L63-L69](../server/Program.cs#L63-L69) appends without checking who submits or whether feedback already exists; `Score` has no range check.
7. **Pipeline output mixes enum representations.** Keys are built with `group.Key.ToString()` (`"Screen"`), while the `Stage` property inside each application is expected to serialize as a number without a `JsonStringEnumConverter` **(verify)**.
8. **Duplicate applications and unsafe lists.** No uniqueness on (job, email), `List<T>` shared across requests, ids from `Count + 1`.
9. **Fake statuses.** `scanHook` ([L39](../server/Program.cs#L39)) and `email-outbox-queued` ([L78](../server/Program.cs#L78)) describe work that does not happen.

## Exercises

Each **Check** runs with `grep` or plain Node; no `dotnet` needed.

1. **Count endpoints.** **Check:** `grep -c "app.Map" server/Program.cs` prints `9`.

2. **Prove scan status is immutable.** **Check:** `grep -n "ResumeScanStatus" server/Program.cs` shows the constructor assignment and `{ get; }` on line 97 and no `set`; list the two lines where a value is supplied (9 and 37).

3. **Reproduce Finding 3.**
   ```js
   import test from "node:test";
   import assert from "node:assert/strict";
   const conflict = (existing, s, e) => existing.some((i) => s < i.endsAt && e > i.startsAt); // L55
   const h = (x) => x * 60;
   test("inverted", () => {
     const ex = [{ startsAt: h(15), endsAt: h(16) }];
     assert.equal(conflict(ex, h(15), h(16)), true);
     assert.equal(conflict(ex, h(16), h(15)), false);
     assert.equal(conflict(ex, h(16), h(17)), false);
   });
   ```
   **Check:** `node --test` reports `# pass 1`. Add an `endsAt > startsAt` guard and a test that the inverted request is rejected.

4. **Literal vs pattern replacement.** **Check:** `"Hi {{candidateName}}".split("{{candidateName}}").join("$&")` (how `string.Replace` behaves) is `"Hi $&"`, while `"Hi {{candidateName}}".replaceAll("{{candidateName}}", "$&")` is `"Hi {{candidateName}}"`. Explain which twin each line models.

5. **Add a scan callback.** Goal: design `POST /api/resume-scans`.
   **Check:** your design makes `ResumeScanStatus` settable only through this endpoint, adds a `Failed` value, authenticates the caller with an HMAC header, and looks applications up by a server-issued scan id rather than the candidate's object key.

6. **Authorize the pipeline.** Goal: restrict [L42-L43](../server/Program.cs#L42-L43).
   **Check:** your design adds an owner (recruiter id) to `JobPosting`, requires authentication, and returns 403 (via `Results.StatusCode(403)` or a policy) for other recruiters; the response omits candidate emails for interviewers.

7. **One feedback per interviewer per interview.** **Check:** your change keys feedback by `(InterviewId, InterviewerId)`, rejects scores outside 1 to 5, and returns 409 for a second submission (or defines an explicit edit endpoint).

## Interview Prompts Grounded In This Code

- Why do you need both "end after start" and the overlap predicate? Use Finding 3.
- What should a scan status gate, and who may change it? Compare Finding 2 with the TS twin's unauthenticated webhook.
- Why should email templates be server-owned? Use Finding 4.
- The pipeline endpoint is the only read model in either twin. What should it return to a recruiter versus an interviewer?

## Verification Notes

Refined on 2026-10-06. Line references were read from source. Findings 3 and 4 and Exercises 3 and 4 were checked by porting the overlap predicate and both replacement behaviours to JavaScript (`node --test`, 2 tests passing). The Exercise 1 and 2 greps were run. `dotnet` was not run; **(verify)** items describe expected framework behaviour.
