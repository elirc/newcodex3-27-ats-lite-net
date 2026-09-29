var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var jobs = new List<JobPosting> { new("job-1", "Senior Full-Stack Engineer", "Build product systems across .NET and React.", true) };
var applications = new List<Application>
{
    new("app-1", "job-1", "Maya Chen", "maya@example.com", "resume-1", ResumeScanStatus.Clean, PipelineStage.Screen, DateTimeOffset.UtcNow.AddDays(-3))
};
var interviews = new List<Interview>
{
    new("int-1", "app-1", "u-interviewer-1", DateTimeOffset.UtcNow.AddDays(2).AddHours(15), DateTimeOffset.UtcNow.AddDays(2).AddHours(16), InterviewKind.Technical)
};
var feedback = new List<Feedback>();

app.MapGet("/api/jobs", () => Results.Ok(jobs));
app.MapPost("/api/jobs", (CreateJobRequest request) =>
{
    var job = new JobPosting($"job-{jobs.Count + 1}", request.Title, request.Description, false);
    jobs.Add(job);
    return Results.Created($"/api/jobs/{job.Id}", job);
});

app.MapPost("/api/jobs/{jobId}/publish", (string jobId) =>
{
    var job = jobs.FirstOrDefault(item => item.Id == jobId);
    if (job is null) return Results.NotFound();
    job.Published = true;
    return Results.Ok(job);
});

app.MapPost("/api/public/jobs/{jobId}/applications", (string jobId, ApplyRequest request) =>
{
    var job = jobs.FirstOrDefault(item => item.Id == jobId && item.Published);
    if (job is null) return Results.NotFound();
    var application = new Application($"app-{applications.Count + 1}", jobId, request.CandidateName, request.CandidateEmail, request.ResumeObjectKey, ResumeScanStatus.Pending, PipelineStage.Applied, DateTimeOffset.UtcNow);
    applications.Add(application);
    return Results.Created($"/api/applications/{application.Id}", new { application, scanHook = $"virus-scan:{request.ResumeObjectKey}" });
});

app.MapGet("/api/jobs/{jobId}/pipeline", (string jobId) =>
    Results.Ok(applications.Where(application => application.JobId == jobId).GroupBy(application => application.Stage).ToDictionary(group => group.Key.ToString(), group => group.ToArray())));

app.MapPost("/api/applications/{applicationId}/stage", (string applicationId, MoveStageRequest request) =>
{
    var application = applications.FirstOrDefault(item => item.Id == applicationId);
    if (application is null) return Results.NotFound();
    application.Stage = request.Stage;
    return Results.Ok(application);
});

app.MapPost("/api/applications/{applicationId}/interviews", (string applicationId, ScheduleInterviewRequest request) =>
{
    var conflict = interviews.Any(item => item.InterviewerId == request.InterviewerId && request.StartsAt < item.EndsAt && request.EndsAt > item.StartsAt);
    if (conflict) return Results.Conflict("Interviewer already has an overlapping interview.");

    var interview = new Interview($"int-{interviews.Count + 1}", applicationId, request.InterviewerId, request.StartsAt, request.EndsAt, request.Kind);
    interviews.Add(interview);
    return Results.Created($"/api/interviews/{interview.Id}", interview);
});

app.MapPost("/api/interviews/{interviewId}/feedback", (string interviewId, SubmitFeedbackRequest request) =>
{
    if (!interviews.Any(item => item.Id == interviewId)) return Results.NotFound();
    var entry = new Feedback($"fb-{feedback.Count + 1}", interviewId, request.Score, request.Notes, request.Criteria, DateTimeOffset.UtcNow);
    feedback.Add(entry);
    return Results.Created($"/api/interviews/{interviewId}/feedback/{entry.Id}", entry);
});

app.MapPost("/api/applications/{applicationId}/email", (string applicationId, SendEmailRequest request) =>
{
    var application = applications.FirstOrDefault(item => item.Id == applicationId);
    if (application is null) return Results.NotFound();
    var body = request.Template
        .Replace("{{candidateName}}", application.CandidateName)
        .Replace("{{stage}}", application.Stage.ToString());
    return Results.Ok(new { to = application.CandidateEmail, subject = request.Subject, body, status = "email-outbox-queued" });
});

app.Run();

class JobPosting(string id, string title, string description, bool published)
{
    public string Id { get; } = id;
    public string Title { get; } = title;
    public string Description { get; } = description;
    public bool Published { get; set; } = published;
}
class Application(string id, string jobId, string candidateName, string candidateEmail, string resumeObjectKey, ResumeScanStatus resumeScanStatus, PipelineStage stage, DateTimeOffset createdAt)
{
    public string Id { get; } = id;
    public string JobId { get; } = jobId;
    public string CandidateName { get; } = candidateName;
    public string CandidateEmail { get; } = candidateEmail;
    public string ResumeObjectKey { get; } = resumeObjectKey;
    public ResumeScanStatus ResumeScanStatus { get; } = resumeScanStatus;
    public PipelineStage Stage { get; set; } = stage;
    public DateTimeOffset CreatedAt { get; } = createdAt;
}
record Interview(string Id, string ApplicationId, string InterviewerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, InterviewKind Kind);
record Feedback(string Id, string InterviewId, int Score, string Notes, Dictionary<string, int> Criteria, DateTimeOffset SubmittedAt);
record CreateJobRequest(string Title, string Description);
record ApplyRequest(string CandidateName, string CandidateEmail, string ResumeObjectKey);
record MoveStageRequest(PipelineStage Stage);
record ScheduleInterviewRequest(string InterviewerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, InterviewKind Kind);
record SubmitFeedbackRequest(int Score, string Notes, Dictionary<string, int> Criteria);
record SendEmailRequest(string Subject, string Template);
enum PipelineStage { Applied, Screen, Interview, Offer, Hired, Rejected }
enum ResumeScanStatus { Pending, Clean, Infected }
enum InterviewKind { Recruiter, Technical, Final }
