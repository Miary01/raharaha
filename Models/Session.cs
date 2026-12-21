using Microsoft.EntityFrameworkCore;
namespace raharaha.Models;
public class Session{
    public int Id { get; set; }

    public string Token { get; set; } = "";

    public DateTime CreatedAt { get; set; }
}