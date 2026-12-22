using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Censio.Server.Data.Migrations;

/// <inheritdoc />
public partial class AddTradeRouteGoods : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte[]>(name: "Loads",
                                           table: "TradeRouteStations",
                                           type: "BLOB",
                                           nullable: true);

        migrationBuilder.AddColumn<byte[]>(name: "Unloads",
                                           table: "TradeRouteStations",
                                           type: "BLOB",
                                           nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Loads",
                                    table: "TradeRouteStations");

        migrationBuilder.DropColumn(name: "Unloads",
                                    table: "TradeRouteStations");
    }
}