using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SupportTicketSystem.DTOs;
using SupportTicketSystem.DTOs.SupportTicketSystem.DTOs;
using SupportTicketSystem.Models;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace SupportTicketSystem.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    [ApiController]
    public class CommentsController : ControllerBase
    {
        private readonly TicketManagementContext _context;

        public CommentsController(TicketManagementContext context) => _context = context;

        #region add comment
        [HttpPost("api/tickets/{id}/comments")]
        public async Task<ActionResult<CommentReadDto>> AddComment(int id, [FromBody] CommentCreateUpdateDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null) return NotFound();

            
            if (userRole != "MANAGER" && ticket.CreatedBy != userId && ticket.AssignedTo != userId)
                return Forbid();

            var comment = new TicketComment
            {
                TicketId = id,
                UserId = userId,
                Comment = dto.Comment,
                CreatedAt = DateTime.Now
            };

            _context.TicketComments.Add(comment);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetComments), new { id = ticket.Id }, await MapComment(comment.Id));
        }
        #endregion

        
        [HttpGet("api/tickets/{id}/comments")]
        public async Task<ActionResult<IEnumerable<CommentReadDto>>> GetComments(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null) return NotFound();

            if (userRole != "MANAGER" && ticket.CreatedBy != userId && ticket.AssignedTo != userId)
                return Forbid();

            var comments = await _context.TicketComments
                .Include(c => c.User).ThenInclude(u => u.Role)
                .Where(c => c.TicketId == id)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync();

            return Ok(comments.Select(c => ManualMap(c)));
        }

       
        [HttpPatch("api/comments/{id}")]
        public async Task<ActionResult<CommentReadDto>> UpdateComment(int id, [FromBody] CommentCreateUpdateDto dto)
        {
            var comment = await _context.TicketComments.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == id);
            if (comment == null) return NotFound();

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            // Rule: Only Author or MANAGER can edit
            if (comment.UserId != userId && userRole != "MANAGER") return Forbid();

            comment.Comment = dto.Comment;
            await _context.SaveChangesAsync();

            return Ok(await MapComment(comment.Id));
        }

        #region delte comment
        [HttpDelete("api/comments/{id}")]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var comment = await _context.TicketComments.FindAsync(id);
            if (comment == null) return NotFound();

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            if (comment.UserId != userId && userRole != "MANAGER") return Forbid();

            _context.TicketComments.Remove(comment);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        #endregion 

        #region manial mapping as we want same output
        private async Task<CommentReadDto> MapComment(int id)
        {
            var c = await _context.TicketComments
                .Include(x => x.User).ThenInclude(u => u.Role)
                .FirstAsync(x => x.Id == id);
            return ManualMap(c);
        }

        
        private static CommentReadDto ManualMap(TicketComment c) => new CommentReadDto
        {
            Id = c.Id,
            Comment = c.Comment,
            CreatedAt = c.CreatedAt ?? DateTime.Now,
            User = new UserReadDto
            {
                Id = c.User.Id,
                Name = c.User.Name,
                Email = c.User.Email,
                CreatedAt = c.User.CreatedAt,
                Role = new RoleDto { Id = c.User.Role.Id, Name = c.User.Role.Name }
            }
        };
        #endregion
    }
}
