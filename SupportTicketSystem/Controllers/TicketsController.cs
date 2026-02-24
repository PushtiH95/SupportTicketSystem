using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.DTOs;
using SupportTicketSystem.Models;
using System.Security.Claims;

namespace SupportTicketSystem.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    public class TicketsController : ControllerBase
    {
        private readonly TicketManagementContext _context;

        public TicketsController(TicketManagementContext context)
        {
            _context = context;
        }

        #region Create Ticket
        [Authorize(Roles = "MANAGER,SUPPORT")]
        [HttpPost]
        public async Task<ActionResult<TicketReadDto>> CreateTicket(TicketCreateDto dto)
        {
            
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return Unauthorized();
            int currentUserId = int.Parse(userIdClaim);

            
            if (dto.Title.Length < 5) return BadRequest("Title must be at least 5 characters.");
            if (dto.Description.Length < 10) return BadRequest("Description must be at least 10 characters.");

            
            var ticket = new Ticket
            {
                Title = dto.Title,
                Description = dto.Description,
                Priority = dto.Priority.ToUpper(),
                
                CreatedBy = currentUserId
            };

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            
            var result = await _context.Tickets
                .Include(t => t.CreatedByNavigation).ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(t => t.Id == ticket.Id);

            
            var response = MapToDto(result!);

            return CreatedAtAction(nameof(GetTickets), new { id = response.Id }, response);
        }
        #endregion

        #region Get All Tickets

        [Authorize(Roles = "MANAGER,SUPPORT,USER")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TicketReadDto>>> GetTickets()
        {
            // 1. Get User ID and Role from the JWT Token
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            // 2. Start the query
            IQueryable<Ticket> query = _context.Tickets
                .Include(t => t.CreatedByNavigation).ThenInclude(u => u.Role)
                .Include(t => t.AssignedToNavigation).ThenInclude(u => u.Role);

            // 3. Apply Filtering based on Role
            if (userRole == "MANAGER")
            {
                // Managers see everything - no filtering needed
            }
            else if (userRole == "SUPPORT")
            {
                // Support sees only tickets assigned to them
                query = query.Where(t => t.AssignedTo == userId);
            }
            else if (userRole == "USER")
            {
                // Users see only tickets they created
                query = query.Where(t => t.CreatedBy == userId);
            }
            else
            {
                return Forbid(); // Unknown role
            }

            // 4. Execute and Map to DTO
            var tickets = await query.ToListAsync();
            return Ok(tickets.Select(t => MapToDto(t)));
        }
        #endregion

        #region asssign 
        [Authorize(Roles = "MANAGER, SUPPORT")]
        [HttpPatch("{id}/assign")]
        public async Task<IActionResult> AssignTicket(int id, [FromBody] TicketAssignDto dto)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null) return NotFound();

            var user = await _context.Users.Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == dto.UserId);

            if (user == null) return BadRequest("User not found.");
            if (user.Role.Name == "USER") return BadRequest("Cannot assign to a USER role.");

            ticket.AssignedTo = dto.UserId;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Assigned successfully" });
        }
        #endregion

        #region  upadte status

        [Authorize(Roles = "MANAGER, SUPPORT")]
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] TicketStatusUpdateDto dto)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null) return NotFound();

            
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int currentUserId = int.Parse(userIdClaim!);

            string oldStatus = ticket.Status;

            
            if (!IsValidTransition(oldStatus, dto.Status.ToUpper()))
                return BadRequest($"Invalid transition from {oldStatus} to {dto.Status}");

            ticket.Status = dto.Status.ToUpper();

            
            var log = new TicketStatusLog
            {
                TicketId = id,
                OldStatus = oldStatus,
                NewStatus = ticket.Status,
                ChangedBy = currentUserId,
                ChangedAt = DateTime.Now
            };

            _context.TicketStatusLogs.Add(log);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Status updated" });
        }
       
        private bool IsValidTransition(string current, string next)
        {
            return current switch
            {
                "OPEN" => next == "IN_PROGRESS",
                "IN_PROGRESS" => next == "RESOLVED",
                "RESOLVED" => next == "CLOSED",
                _ => false
            };
        }
        #endregion
        private static TicketReadDto MapToDto(Ticket t)
        {
            return new TicketReadDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                CreatedAt = t.CreatedAt ?? DateTime.Now,
                CreatedBy = new UserReadDto
                {
                    Id = t.CreatedByNavigation.Id,
                    Name = t.CreatedByNavigation.Name,
                    Email = t.CreatedByNavigation.Email,
                    CreatedAt = t.CreatedByNavigation.CreatedAt,
                    Role = new RoleDto { Id = t.CreatedByNavigation.Role.Id, Name = t.CreatedByNavigation.Role.Name }
                },
                AssignedTo = t.AssignedToNavigation == null ? null : new UserReadDto
                {
                    Id = t.AssignedToNavigation.Id,
                    Name = t.AssignedToNavigation.Name,
                    Email = t.AssignedToNavigation.Email,
                    CreatedAt = t.AssignedToNavigation.CreatedAt,
                    Role = new RoleDto { Id = t.AssignedToNavigation.Role.Id, Name = t.AssignedToNavigation.Role.Name }
                }
            };
        }

        #region delete tucket
        [Authorize(Roles = "MANAGER")] 
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTicket(int id)
        {
            
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null)
            {
                return NotFound(new { message = $"Ticket with ID {id} not found." });
            }
            
            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();
            return NoContent();
        }
        #endregion
    }
}
