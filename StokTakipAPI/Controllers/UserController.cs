using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using StokTakipAPI.Data;
using StokTakipAPI.Models;
using Microsoft.EntityFrameworkCore;
using StokTakipAPI.Models.DTOs;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace StokTakipAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        
        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _context.Users.Select(u => new UserRequest
            {
                Email = u.Email,
                Password = u.Password
            }).ToListAsync();

            
            return Ok(_context.Users);
        }

        // POST: api/users/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] UserRequest newUser)
        {

            if (newUser.Email.Length > 256 || newUser.Password.Length > 100)
            {
                return BadRequest("Input values are too long.");
            }

            if (string.IsNullOrWhiteSpace(newUser.Email) || string.IsNullOrWhiteSpace(newUser.Password))
            {
                return BadRequest("Email and password are required.");
            }

            if (!IsValidEmail(newUser.Email))
            {
                return BadRequest("Please enter a valid email address.");
            }

            if (newUser.Password.Length < 6)
            {
                return BadRequest("Password must be at least 6 characters long.");
            }

            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == newUser.Email);
            if (existingUser != null)
            {
                return BadRequest("This email is already registered.");
            }

            var (hashedPassword, saltBase64) = GenerateHashedPassword(newUser.Password);

            var user = new User
            {
                Id = Guid.NewGuid().ToString(),
                Email = newUser.Email,
                Password = hashedPassword,
                Salt = saltBase64
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Register successful.", userId = user.Id });
        }

        // POST: api/users/login
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] UserRequest loginRequest)
        {
            if (loginRequest.Email.Length > 256 || loginRequest.Password.Length > 100)
            {
                return BadRequest("Input values are too long.");
            }

            if (string.IsNullOrWhiteSpace(loginRequest.Email) || string.IsNullOrWhiteSpace(loginRequest.Password))
            {
                return BadRequest("Email and password are required.");
            }

            if (!IsValidEmail(loginRequest.Email))
            {
                return BadRequest("Please enter a valid email address.");
            }

            if (loginRequest.Password.Length < 6)
            {
                return BadRequest("Password must be at least 6 characters long.");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == loginRequest.Email);

            if (user == null)
            {
                return Unauthorized("Invalid email or password.");
            }

            if (string.IsNullOrEmpty(user.Salt)) // eski kullanıcı ise 
            {
                if (user.Password != loginRequest.Password)
                {
                    return Unauthorized("Invalid email or password.");
                }

                // Şifre doğruysa hash’leyip veritabanında güncelle
                var hashed = GenerateHashedPassword(loginRequest.Password);
                user.Password = hashed.HashedPassword;
                user.Salt = hashed.SaltBase64;

                _context.Users.Update(user);
                await _context.SaveChangesAsync();
            } else
            {
                bool isValid = VerifyPassword(loginRequest.Password, user.Password, user.Salt);
                if (!isValid)
                {
                    return Unauthorized("Invalid email or password.");
                }
            }
            

            return Ok(new { message = "Login successful.", userId = user.Id });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _context.Users.FindAsync(id);
            var warehouses = await _context.Warehouses.Where(w => w.UserId == id).ToListAsync();
            var userWarehouses = await _context.UserWarehouses.Where(uw => uw.UserId == id).ToListAsync();

            if (user == null) return NotFound();

            if (warehouses != null)
            {
                foreach (var warehouse in warehouses)
                {
                    var products = await _context.Products.Where(p => p.WarehouseId == warehouse.Id).ToListAsync();

                    if (products != null)
                    {
                        foreach (var product in products)
                        {
                            _context.Products.Remove(product);
                        }
                    }
                    _context.Warehouses.Remove(warehouse);
                }
            }

            if (userWarehouses != null)
            {
                foreach (var userwarehouse in userWarehouses)
                {
                    _context.UserWarehouses.Remove(userwarehouse);
                }
            }

            _context.Users.Remove(user);

            await _context.SaveChangesAsync();

            return Ok();
        }


        private bool IsValidEmail(string email)
        {
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        public static (string HashedPassword, string SaltBase64) GenerateHashedPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(128 / 8);
            string saltBase64 = Convert.ToBase64String(salt);

            string hashedPassword = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 100000,
                numBytesRequested: 256 / 8));

            return (hashedPassword, saltBase64);
        }

        public static bool VerifyPassword(string enteredPassword, string storedHash, string storedSaltBase64)
        {
            byte[] salt = Convert.FromBase64String(storedSaltBase64);

            string enteredHash = Convert.ToBase64String(KeyDerivation.Pbkdf2(
                password: enteredPassword,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 100000,
                numBytesRequested: 256 / 8));

            return storedHash == enteredHash;
        }

    }
}

