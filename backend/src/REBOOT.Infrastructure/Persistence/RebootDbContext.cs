using Microsoft.EntityFrameworkCore;

namespace REBOOT.Infrastructure.Persistence;

/// <summary>
/// Persistence boundary for REBOOT. Add entities and mappings after the product requirements define them.
/// </summary>
public sealed class RebootDbContext(DbContextOptions<RebootDbContext> options) : DbContext(options)
{
}
