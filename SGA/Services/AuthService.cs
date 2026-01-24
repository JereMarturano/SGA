using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SGA.Data;
using SGA.Helpers;
using SGA.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SGA.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    public AuthService(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public async Task<(string? Token, string? Error)> LoginAsync(string dni, string password)
    {
        var user = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.DNI == dni);

        if (user == null) 
        {
             Console.WriteLine($"[Auth] Login Failed: User with DNI '{dni}' not found.");
             return (null, "Usuario no encontrado.");
        }
        
        if (user.Estado != "Activo") 
        {
             Console.WriteLine($"[Auth] Login Failed: User '{user.Nombre}' is not Active (Estado: {user.Estado}).");
             return (null, "Usuario inactivo.");
        }

        // Verify password
        if (!PasswordHelper.VerifyPassword(password, user.ContrasenaHash))
        {
            Console.WriteLine($"[Auth] Login Failed: Password mismatch for user '{user.Nombre}'.");
            return (null, "Contraseña incorrecta.");
        }

        // Generate Token
        var tokenHandler = new JwtSecurityTokenHandler();
        var keyStr = _configuration["Jwt:Key"];
        
        if (string.IsNullOrEmpty(keyStr))
            throw new Exception("Configuración 'Jwt:Key' no encontrada en el servidor.");
            
        if (keyStr.Length < 32)
            throw new Exception($"La clave JWT es muy corta ({keyStr.Length} caracteres). Debe tener al menos 32.");

        var key = Encoding.UTF8.GetBytes(keyStr);
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.UsuarioId.ToString()),
                new Claim(ClaimTypes.Name, user.Nombre),
                new Claim(ClaimTypes.Role, user.Rol.ToString())
            }),
            Expires = DateTime.UtcNow.AddDays(7),
            Issuer = _configuration["Jwt:Issuer"],
            Audience = _configuration["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return (tokenHandler.WriteToken(token), null);
    }

    public async Task<Usuario> RegisterAsync(Usuario usuario)
    {
        usuario.ContrasenaHash = PasswordHelper.HashPassword(usuario.ContrasenaHash);
        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();
        return usuario;
    }
}
