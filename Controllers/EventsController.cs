using CalendarApi.Data;
using CalendarApi.DTOs;
using CalendarApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CalendarApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly AppDbContext _context;

    public EventsController(AppDbContext context)
    {
        _context = context;
    }

    // Helper to get current user from database using Firebase UID
    private async Task<User> GetCurrentUserAsync()
    {
        var firebaseUid = User.FindFirst("user_id")?.Value ?? User.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(firebaseUid))
        {
            throw new UnauthorizedAccessException("Invalid user token - no UID found");
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);
        if (user == null)
        {
            throw new UnauthorizedAccessException("User not found in database");
        }

        return user;
    }

    // GET: api/events
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventResponseDto>>> GetEvents()
    {
        var user = await GetCurrentUserAsync();
        var events = await _context.Events
            .Where(e => e.UserId == user.Id)
            .OrderBy(e => e.StartDate)
            .Select(e => new EventResponseDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                AllDay = e.AllDay,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync();

        return Ok(events);
    }

    // GET: api/events/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<EventResponseDto>> GetEvent(int id)
    {
        var user = await GetCurrentUserAsync();
        var calendarEvent = await _context.Events
            .Where(e => e.Id == id && e.UserId == user.Id)
            .Select(e => new EventResponseDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                AllDay = e.AllDay,
                CreatedAt = e.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (calendarEvent == null)
        {
            throw new KeyNotFoundException($"Event with id {id} not found");
        }

        return calendarEvent;
    }

    // POST: api/events
    [HttpPost]
    public async Task<ActionResult<EventResponseDto>> CreateEvent([FromBody] CreateEventDto dto)
    {
        if (!ModelState.IsValid)
        {
            throw new ArgumentException("Invalid event data");
        }

        if (dto.EndDate <= dto.StartDate)
        {
            throw new ArgumentException("End date must be after start date");
        }

        var user = await GetCurrentUserAsync();
        var calendarEvent = new CalendarEvent
        {
            UserId = user.Id,
            Title = dto.Title,
            Description = dto.Description,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            AllDay = dto.AllDay
        };

        _context.Events.Add(calendarEvent);
        await _context.SaveChangesAsync();

        var response = new EventResponseDto
        {
            Id = calendarEvent.Id,
            Title = calendarEvent.Title,
            Description = calendarEvent.Description,
            StartDate = calendarEvent.StartDate,
            EndDate = calendarEvent.EndDate,
            AllDay = calendarEvent.AllDay,
            CreatedAt = calendarEvent.CreatedAt
        };

        return CreatedAtAction(nameof(GetEvent), new { id = calendarEvent.Id }, response);
    }

    // PUT: api/events/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateEvent(int id, [FromBody] UpdateEventDto dto)
    {
        var user = await GetCurrentUserAsync();
        var calendarEvent = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == user.Id);

        if (calendarEvent == null)
        {
            throw new KeyNotFoundException($"Event with id {id} not found");
        }

        if (dto.Title != null)
            calendarEvent.Title = dto.Title;
        if (dto.Description != null)
            calendarEvent.Description = dto.Description;
        if (dto.StartDate.HasValue)
            calendarEvent.StartDate = dto.StartDate.Value;
        if (dto.EndDate.HasValue)
            calendarEvent.EndDate = dto.EndDate.Value;
        if (dto.AllDay.HasValue)
            calendarEvent.AllDay = dto.AllDay.Value;

        // Validate that end date is after start date
        if (calendarEvent.EndDate <= calendarEvent.StartDate)
        {
            throw new ArgumentException("End date must be after start date");
        }

        _context.Entry(calendarEvent).State = EntityState.Modified;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/events/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        var user = await GetCurrentUserAsync();
        var calendarEvent = await _context.Events
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == user.Id);

        if (calendarEvent == null)
        {
            throw new KeyNotFoundException($"Event with id {id} not found");
        }

        _context.Events.Remove(calendarEvent);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
