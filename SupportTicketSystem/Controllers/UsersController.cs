using BCrypt.Net;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.DTOs;
using SupportTicketSystem.Models;
using SupportTicketSystem.Services;

namespace SupportTicketSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "MANAGER")]
    public class UsersController : ControllerBase
    {
        private readonly TicketManagementContext _context;
        private readonly IEmailService _emailService; 

        public UsersController(TicketManagementContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers()
        {
            var users = await _context.Users
                 .Include(u => u.Role)
                  .Select(u => new UserReadDto
                  {
                      Id = u.Id,
                      Name = u.Name,
                      Email = u.Email,
                      Role = new RoleDto
                      {
                          Id = u.Role.Id,
                          Name = u.Role.Name
                      }
                  }).
                 ToListAsync();
            return Ok(users);
        }

        [HttpPost]
        public async Task<ActionResult<UserReadDto>> CreateUser(UserCreateDto userDto)
        {
            if (await _context.Users.AnyAsync(u => u.Email == userDto.Email))
            {
                return BadRequest("Email already exists.");
            }

            var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == userDto.Role.ToUpper());
            if (role == null)
            {
                return BadRequest("Invalid role specified.");
            }

            var user = new User
            {
                Name = userDto.Name,
                Email = userDto.Email,
                Password = BCrypt.Net.BCrypt.HashPassword(userDto.Password),
                RoleId = role.Id,
               
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

       
            BackgroundJob.Enqueue<IEmailService>(service => service.SendWelcomeEmail(user.Email, user.Name));
           

            var response = new UserReadDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = new RoleDto { Id = role.Id, Name = role.Name },
                CreatedAt = user.CreatedAt
            };

            return CreatedAtAction(nameof(GetUsers), new { id = user.Id }, response);
        }
    }
}