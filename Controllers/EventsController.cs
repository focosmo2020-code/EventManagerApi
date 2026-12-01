using EventManagerApi.Data;
using EventManagerApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagerApi.Controllers;

// MVC controller (views). The REST API lives in EventsApiController at /api/events.
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize]
public class EventsController : Controller
{
    private readonly AppDbContext _context;

    public EventsController(AppDbContext context)
    {
        _context = context;
    }

    // Public: anyone can browse the event list
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var events = await _context.Events
            .AsNoTracking()
            .Include(e => e.Attendees)
            .OrderBy(e => e.Date)
            .ToListAsync();
        return View(events);
    }

    // Public: guests see event details; the attendee list is hidden in the view unless signed in
    [AllowAnonymous]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var ev = await _context.Events
            .AsNoTracking()
            .Include(e => e.Attendees)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();

        return View(ev);
    }

    // ---------- Organizer only: Create / Edit / Delete ----------

    [Authorize(Roles = "Organizer")]
    public IActionResult Create()
    {
        return View(new Event { Date = DateTime.Today.AddDays(7).AddHours(18) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Create([Bind("Title,Description,Date,Location")] Event model)
    {
        if (!ModelState.IsValid) return View(model);

        _context.Events.Add(model);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var ev = await _context.Events.FindAsync(id);
        if (ev == null) return NotFound();

        return View(ev);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,Date,Location")] Event model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) return View(model);

        var ev = await _context.Events.FindAsync(id);
        if (ev == null) return NotFound();

        ev.Title = model.Title;
        ev.Description = model.Description;
        ev.Date = model.Date;
        ev.Location = model.Location;

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var ev = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();

        return View(ev);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ev = await _context.Events.FindAsync(id);
        if (ev != null)
        {
            _context.Events.Remove(ev); // cascades to attendees
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- Organizer only: manage attendees ----------

    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> AddAttendee(int? eventId)
    {
        if (eventId == null) return NotFound();

        var ev = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null) return NotFound();

        ViewBag.EventTitle = ev.Title;
        return View(new Attendee { EventId = ev.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> AddAttendee(int eventId, [Bind("Name,Email")] Attendee model)
    {
        var ev = await _context.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.EventTitle = ev.Title;
            model.EventId = eventId;
            return View(model);
        }

        model.EventId = eventId;
        _context.Attendees.Add(model);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = eventId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Organizer")]
    public async Task<IActionResult> RemoveAttendee(int eventId, string attendeeId)
    {
        var attendee = await _context.Attendees
            .FirstOrDefaultAsync(a => a.Id == attendeeId && a.EventId == eventId);
        if (attendee != null)
        {
            _context.Attendees.Remove(attendee);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Details), new { id = eventId });
    }
}
