using Microsoft.EntityFrameworkCore;

namespace Censio.Server.Data;

/// <summary>
/// The Entity Framework context of the server database.
/// </summary>
internal sealed class CensioDbContext : DbContext
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="CensioDbContext"/> class.
    /// </summary>
    /// <param name="options">The context options</param>
    public CensioDbContext(DbContextOptions<CensioDbContext> options)
        : base(options)
    {
    }

    #endregion // Constructors

    #region Methods

    /// <summary>
    /// Configures the tables of the profiles, ticks and islands.
    /// </summary>
    /// <param name="modelBuilder">The model builder</param>
    private static void ConfigureTickTables(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProfileRow>(entity =>
                                        {
                                            entity.ToTable("Profiles");
                                            entity.HasKey(row => row.Id);
                                        });

        modelBuilder.Entity<TickRow>(entity =>
                                     {
                                         entity.ToTable("Ticks");
                                         entity.HasKey(row => row.Number);
                                         entity.Property(row => row.Number).ValueGeneratedOnAdd();
                                         entity.HasIndex(row => row.Id).IsUnique();
                                         entity.HasIndex(row => new
                                                                {
                                                                    row.ProfileId,
                                                                    row.ReceiveTicks,
                                                                    row.Number
                                                                });
                                     });

        modelBuilder.Entity<IslandRow>(entity =>
                                       {
                                           entity.ToTable("Islands");
                                           entity.HasKey(row => row.Id);
                                           entity.HasIndex(row => new
                                                                  {
                                                                      row.ProfileId,
                                                                      row.SessionGuid,
                                                                      row.IslandId,
                                                                      row.AreaIndex
                                                                  }).IsUnique();
                                       });

        modelBuilder.Entity<TickIslandRow>(entity =>
                                           {
                                               entity.ToTable("TickIslands");
                                               entity.HasKey(row => row.Id);
                                               entity.HasIndex(row => new
                                                                      {
                                                                          row.TickNumber,
                                                                          row.Position
                                                                      }).IsUnique();
                                           });
    }

    /// <summary>
    /// Configures the tables of the tick entries, the tick map pairs, the hourly points and the hourly islands.
    /// </summary>
    /// <param name="modelBuilder">The model builder</param>
    private static void ConfigureEntryTables(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TickEntryRow>(entity =>
                                          {
                                              entity.ToTable("TickEntries");
                                              entity.HasKey(row => row.Id);
                                              entity.HasIndex(row => new
                                                                     {
                                                                         row.TickIslandId,
                                                                         row.Position
                                                                     }).IsUnique();
                                              entity.HasIndex(row => new
                                                                     {
                                                                         row.TickIslandId,
                                                                         row.ProductGuid,
                                                                         row.Position
                                                                     });
                                          });

        modelBuilder.Entity<TickMapPairRow>(entity =>
                                            {
                                                entity.ToTable("TickMapPairs");
                                                entity.HasKey(row => row.Id);
                                                entity.HasIndex(row => row.EntryId);
                                            });

        modelBuilder.Entity<HourlyPointRow>(entity =>
                                            {
                                                entity.ToTable("HourlyPoints");
                                                entity.HasKey(row => row.Number);
                                                entity.Property(row => row.Number).ValueGeneratedOnAdd();
                                                entity.HasIndex(row => new
                                                                       {
                                                                           row.ProfileId,
                                                                           row.HourTicks
                                                                       }).IsUnique();
                                            });

        modelBuilder.Entity<HourlyIslandRow>(entity =>
                                             {
                                                 entity.ToTable("HourlyIslands");
                                                 entity.HasKey(row => row.Id);
                                                 entity.HasIndex(row => new
                                                                        {
                                                                            row.PointNumber,
                                                                            row.SessionGuid,
                                                                            row.IslandId,
                                                                            row.AreaIndex
                                                                        }).IsUnique();
                                             });
    }

    /// <summary>
    /// Configures the tables of the hourly entries, the hourly map pairs, the folded ticks and the deleted profiles.
    /// </summary>
    /// <param name="modelBuilder">The model builder</param>
    private static void ConfigureHourlyTables(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HourlyEntryRow>(entity =>
                                            {
                                                entity.ToTable("HourlyEntries");
                                                entity.HasKey(row => row.Id);
                                                entity.HasIndex(row => new
                                                                       {
                                                                           row.HourlyIslandId,
                                                                           row.ProductGuid
                                                                       }).IsUnique();
                                            });

        modelBuilder.Entity<HourlyMapPairRow>(entity =>
                                              {
                                                  entity.ToTable("HourlyMapPairs");
                                                  entity.HasKey(row => row.Id);
                                                  entity.HasIndex(row => new
                                                                         {
                                                                             row.EntryId,
                                                                             row.Kind,
                                                                             row.Guid
                                                                         }).IsUnique();
                                              });

        modelBuilder.Entity<FoldedTickRow>(entity =>
                                           {
                                               entity.ToTable("FoldedTicks");
                                               entity.HasKey(row => row.Number);
                                               entity.Property(row => row.Number).ValueGeneratedOnAdd();
                                               entity.HasIndex(row => row.Id).IsUnique();
                                               entity.HasIndex(row => row.PointNumber);
                                           });

        modelBuilder.Entity<DeletedProfileRow>(entity =>
                                               {
                                                   entity.ToTable("DeletedProfiles");
                                                   entity.HasKey(row => row.TombstoneId);
                                                   entity.Property(row => row.TombstoneId).ValueGeneratedNever();
                                               });
    }

    /// <summary>
    /// Configures the tables of the trade routes, the catalog and the icons.
    /// </summary>
    /// <param name="modelBuilder">The model builder</param>
    private static void ConfigureRouteAndCatalogTables(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TradeRouteSetRow>(entity =>
                                              {
                                                  entity.ToTable("TradeRouteSets");
                                                  entity.HasKey(row => row.ProfileId);
                                                  entity.Property(row => row.ProfileId).ValueGeneratedNever();
                                              });

        modelBuilder.Entity<TradeRouteRow>(entity =>
                                           {
                                               entity.ToTable("TradeRoutes");
                                               entity.HasKey(row => row.Id);
                                               entity.HasIndex(row => new
                                                                      {
                                                                          row.ProfileId,
                                                                          row.Position
                                                                      }).IsUnique();
                                           });

        modelBuilder.Entity<TradeRouteStationRow>(entity =>
                                                  {
                                                      entity.ToTable("TradeRouteStations");
                                                      entity.HasKey(row => row.Id);
                                                      entity.HasIndex(row => new
                                                                             {
                                                                                 row.TradeRouteId,
                                                                                 row.Position
                                                                             }).IsUnique();

                                                      // Skeleton: removed with the implementation
                                                      entity.Ignore(row => row.Loads);
                                                      entity.Ignore(row => row.Unloads);
                                                  });

        modelBuilder.Entity<CatalogRow>(entity =>
                                        {
                                            entity.ToTable("Catalog");
                                            entity.HasKey(row => row.Id);
                                            entity.Property(row => row.Id).ValueGeneratedNever();
                                        });

        modelBuilder.Entity<IconRow>(entity =>
                                     {
                                         entity.ToTable("Icons");
                                         entity.HasKey(row => row.Reference);
                                     });
    }

    #endregion // Methods

    #region DbContext

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureTickTables(modelBuilder);
        ConfigureEntryTables(modelBuilder);
        ConfigureHourlyTables(modelBuilder);
        ConfigureRouteAndCatalogTables(modelBuilder);
    }

    #endregion // DbContext
}