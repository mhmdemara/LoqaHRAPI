using System.Net;
using LoqaHR.Access.DbContext;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Handlers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Workflow;

/// <summary>
/// E-mails for approvals, queued as background jobs (the request never waits for SMTP).
///   Workflow:EmailNotifications   true (default) / false
///   App:WebUrl                    link to the web app in the e-mail, e.g. https://ess.example.com (optional)
/// </summary>
public class WorkflowEmailNotifier
{
	private readonly AppDbContext _db;
	private readonly IBackgroundJobQueue _jobs;
	private readonly IConfiguration _config;
	private readonly ILogger<WorkflowEmailNotifier>? _logger;

	public WorkflowEmailNotifier(AppDbContext db, IBackgroundJobQueue jobs, IConfiguration config, ILogger<WorkflowEmailNotifier>? logger = null)
	{
		_db = db;
		_jobs = jobs;
		_config = config;
		_logger = logger;
	}

	public bool Enabled => !string.Equals(_config["Workflow:EmailNotifications"], "false", StringComparison.OrdinalIgnoreCase);

	/// <summary>A step is waiting for these users (assignee + delegates).</summary>
	public async Task ApprovalNeededAsync(IEnumerable<int> userIds, string requestName, string requesterName)
	{
		if (!Enabled) return;
		try
		{
			var ids = userIds.Distinct().ToList();
			var people = await _db.Users.Where(u => ids.Contains(u.Id) && u.Email != null && u.Email != "")
				.Select(u => new { u.Email, u.FirstName })
				.ToListAsync();

			foreach (var p in people)
			{
				await _jobs.EnqueueAsync(new EmailPayload
				{
					To = new List<string> { p.Email! },
					Subject = $"طلب بانتظار موافقتك | Approval needed: {requestName}",
					Content = WorkflowEmailTemplates.ApprovalNeeded(p.FirstName, requestName, requesterName, _config["App:WebUrl"]),
				});
			}
		}
		catch (Exception ex)
		{
			// a mail problem must never break the approval itself
			_logger?.LogWarning(ex, "Could not queue approval e-mails for {Request}", requestName);
		}
	}
}

public static class WorkflowEmailTemplates
{
	private static string E(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);

	private static string Link(string? webUrl) =>
		string.IsNullOrWhiteSpace(webUrl)
			? string.Empty
			: $"<p style=\"margin:24px 0\"><a href=\"{E(webUrl.TrimEnd('/'))}/request-management/pending-requests-list\" style=\"background:#1f6f6a;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none\">فتح الطلبات المعلقة | Open pending requests</a></p>";

	private static string Wrap(string arabic, string english, string? webUrl) =>
		"<div style=\"font-family:Tahoma,Arial,sans-serif;font-size:14px;color:#222\">"
		+ $"<div dir=\"rtl\" style=\"text-align:right\">{arabic}</div>"
		+ "<hr style=\"border:none;border-top:1px solid #ddd;margin:20px 0\"/>"
		+ $"<div dir=\"ltr\" style=\"text-align:left\">{english}</div>"
		+ Link(webUrl)
		+ "</div>";

	public static string ApprovalNeeded(string? firstName, string requestName, string requesterName, string? webUrl) =>
		Wrap(
			$"<p>مرحباً {E(firstName)}،</p><p>لديك طلب <b>{E(requestName)}</b> من <b>{E(requesterName)}</b> بانتظار موافقتك.</p>",
			$"<p>Hello {E(firstName)},</p><p>A <b>{E(requestName)}</b> from <b>{E(requesterName)}</b> is waiting for your approval.</p>",
			webUrl);

	public static string PendingReminder(string? firstName, int count, int oldestDays, string? webUrl) =>
		Wrap(
			$"<p>مرحباً {E(firstName)}،</p><p>لديك <b>{count}</b> طلب/طلبات بانتظار موافقتك، أقدمها منذ <b>{oldestDays}</b> يوم.</p>",
			$"<p>Hello {E(firstName)},</p><p>You have <b>{count}</b> request(s) waiting for your approval, the oldest for <b>{oldestDays}</b> day(s).</p>",
			webUrl);
}
