using Microsoft.EntityFrameworkCore;

namespace Savanna.API.Persistence;

public sealed class SavannaDbContext(DbContextOptions<SavannaDbContext> options) : DbContext(options)
{
}
