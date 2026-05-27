using System.Security.Claims;
using ksp1.Models;
using ksp1.Security;
using ksp1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ksp1.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class MessagesController : Controller
    {
        private readonly IAdminMessageStore _messageStore;

        public MessagesController(IAdminMessageStore messageStore)
        {
            _messageStore = messageStore;
        }

        private int CurrentUserId
        {
            get
            {
                var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(value, out var id) ? id : 0;
            }
        }

        [HttpGet]
        public IActionResult Send()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> MyMessages()
        {
            var userId = CurrentUserId;
            var messages = await _messageStore.GetAllAsync();
            return View(messages
                .Where(x => x.IsFromAdmin && (x.IsBroadcast || x.RecipientUserId == userId))
                .OrderByDescending(x => x.CreatedAt)
                .ToList());
        }

        [HttpPost]
        public async Task<IActionResult> Send(string subject, string body)
        {
            subject = (subject ?? string.Empty).Trim();
            body = (body ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(body))
            {
                TempData["MessageError"] = "Konu ve mesaj alani zorunludur.";
                return RedirectToAction(nameof(Send));
            }

            if (subject.Length > 120)
            {
                subject = subject[..120];
            }

            if (body.Length > 2000)
            {
                body = body[..2000];
            }

            await _messageStore.AddAsync(new AdminMessage
            {
                SenderUserId = CurrentUserId,
                SenderUserName = User.Identity?.Name ?? "Kullanici",
                Subject = subject,
                Body = body,
                CreatedAt = DateTime.Now
            });

            TempData["MessageSuccess"] = "Mesajin admine gonderildi.";
            return RedirectToAction(nameof(Send));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet]
        public async Task<IActionResult> Inbox()
        {
            var messages = await _messageStore.GetAllAsync();
            return View(messages
                .Where(x => !x.IsFromAdmin)
                .OrderByDescending(x => x.CreatedAt)
                .ToList());
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet]
        public IActionResult Broadcast()
        {
            return View();
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<IActionResult> Broadcast(string subject, string body)
        {
            subject = (subject ?? string.Empty).Trim();
            body = (body ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(body))
            {
                TempData["BroadcastError"] = "Konu ve mesaj zorunludur.";
                return RedirectToAction(nameof(Broadcast));
            }

            await _messageStore.AddAsync(new AdminMessage
            {
                SenderUserId = CurrentUserId,
                SenderUserName = User.Identity?.Name ?? "Admin",
                Subject = subject.Length > 120 ? subject[..120] : subject,
                Body = body.Length > 2000 ? body[..2000] : body,
                CreatedAt = DateTime.Now,
                IsFromAdmin = true,
                IsBroadcast = true
            });

            TempData["BroadcastSuccess"] = "Mesaj tum kullanicilara gonderildi.";
            return RedirectToAction(nameof(Broadcast));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<IActionResult> MarkRead(string id)
        {
            await _messageStore.MarkReadAsync(id);
            return RedirectToAction(nameof(Inbox));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            await _messageStore.DeleteAsync(id);
            return RedirectToAction(nameof(Inbox));
        }
    }
}
