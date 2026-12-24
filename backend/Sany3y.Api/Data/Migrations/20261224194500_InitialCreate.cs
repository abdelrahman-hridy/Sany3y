using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Sany3y.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261224194500_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ServiceCategories",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceCategories", x => x.Code);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                FullName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                PasswordHash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.UserId);
            });

        migrationBuilder.CreateTable(
            name: "SubCategories",
            columns: table => new
            {
                Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CategoryCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SubCategories", x => x.Code);
                table.UniqueConstraint("AK_SubCategories_CategoryCode_Code", x => new { x.CategoryCode, x.Code });
                table.ForeignKey(
                    name: "FK_SubCategories_ServiceCategories_CategoryCode",
                    column: x => x.CategoryCode,
                    principalTable: "ServiceCategories",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Bids",
            columns: table => new
            {
                BidId = table.Column<Guid>(type: "uuid", nullable: false),
                RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                TechnicianId = table.Column<Guid>(type: "uuid", nullable: false),
                Price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                EtaMinutes = table.Column<short>(type: "smallint", nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bids", x => x.BidId);
                table.CheckConstraint("CK_Bids_Eta", "\"EtaMinutes\" > 0");
                table.CheckConstraint("CK_Bids_Price", "\"Price\" > 0");
            });

        migrationBuilder.CreateTable(
            name: "Requests",
            columns: table => new
            {
                RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                CategoryCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                SubCategoryCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ZoneClass = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                Latitude = table.Column<double>(type: "double precision", nullable: false),
                Longitude = table.Column<double>(type: "double precision", nullable: false),
                DistanceKm = table.Column<float>(type: "real", nullable: false),
                IsPeakHour = table.Column<bool>(type: "boolean", nullable: false),
                IsWeekend = table.Column<bool>(type: "boolean", nullable: false),
                BenchmarkPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                PriceRangeMin = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                PriceRangeMax = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                PredictionId = table.Column<int>(type: "integer", nullable: false),
                ModelVersion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                CustomerOfferPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                AcceptedBidId = table.Column<Guid>(type: "uuid", nullable: true),
                AssignedTechnicianId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                AcceptedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Requests", x => x.RequestId);
                table.CheckConstraint("CK_Requests_Benchmark", "\"BenchmarkPrice\" >= 0");
                table.CheckConstraint("CK_Requests_Distance", "\"DistanceKm\" >= 0 AND \"DistanceKm\" <= 50");
                table.CheckConstraint("CK_Requests_Location", "\"Latitude\" >= -90 AND \"Latitude\" <= 90 AND \"Longitude\" >= -180 AND \"Longitude\" <= 180");
                table.CheckConstraint("CK_Requests_Offer", "\"CustomerOfferPrice\" IS NULL OR (\"CustomerOfferPrice\" >= \"PriceRangeMin\" AND \"CustomerOfferPrice\" <= \"PriceRangeMax\")");
                table.CheckConstraint("CK_Requests_PriceRange", "\"PriceRangeMin\" <= \"PriceRangeMax\"");
                table.ForeignKey(
                    name: "FK_Requests_Bids_AcceptedBidId",
                    column: x => x.AcceptedBidId,
                    principalTable: "Bids",
                    principalColumn: "BidId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Requests_ServiceCategories_CategoryCode",
                    column: x => x.CategoryCode,
                    principalTable: "ServiceCategories",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Requests_SubCategories_CategoryCode_SubCategoryCode",
                    columns: x => new { x.CategoryCode, x.SubCategoryCode },
                    principalTable: "SubCategories",
                    principalColumns: new[] { "CategoryCode", "Code" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Requests_Users_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Technicians",
            columns: table => new
            {
                TechnicianId = table.Column<Guid>(type: "uuid", nullable: false),
                CategoryCode = table.Column<string>(type: "character varying(64)", nullable: false),
                YearsExperience = table.Column<int>(type: "integer", nullable: true),
                LastKnownLatitude = table.Column<double>(type: "double precision", nullable: true),
                LastKnownLongitude = table.Column<double>(type: "double precision", nullable: true),
                LocationUpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsOnline = table.Column<bool>(type: "boolean", nullable: false),
                ActiveRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                AverageRating = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                RatingCount = table.Column<int>(type: "integer", nullable: false),
                VerificationStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Technicians", x => x.TechnicianId);
                table.CheckConstraint("CK_Technicians_AverageRating", "\"AverageRating\" >= 0 AND \"AverageRating\" <= 5");
                table.CheckConstraint("CK_Technicians_Latitude", "\"LastKnownLatitude\" IS NULL OR (\"LastKnownLatitude\" >= -90 AND \"LastKnownLatitude\" <= 90)");
                table.CheckConstraint("CK_Technicians_Longitude", "\"LastKnownLongitude\" IS NULL OR (\"LastKnownLongitude\" >= -180 AND \"LastKnownLongitude\" <= 180)");
                table.ForeignKey(
                    name: "FK_Technicians_Requests_ActiveRequestId",
                    column: x => x.ActiveRequestId,
                    principalTable: "Requests",
                    principalColumn: "RequestId",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_Technicians_ServiceCategories_CategoryCode",
                    column: x => x.CategoryCode,
                    principalTable: "ServiceCategories",
                    principalColumn: "Code",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Technicians_Users_TechnicianId",
                    column: x => x.TechnicianId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Reviews",
            columns: table => new
            {
                ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                TechnicianId = table.Column<Guid>(type: "uuid", nullable: false),
                Rating = table.Column<byte>(type: "smallint", nullable: false),
                ReviewText = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reviews", x => x.ReviewId);
                table.CheckConstraint("CK_Reviews_Rating", "\"Rating\" >= 1 AND \"Rating\" <= 5");
                table.ForeignKey(
                    name: "FK_Reviews_Requests_RequestId",
                    column: x => x.RequestId,
                    principalTable: "Requests",
                    principalColumn: "RequestId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reviews_Technicians_TechnicianId",
                    column: x => x.TechnicianId,
                    principalTable: "Technicians",
                    principalColumn: "TechnicianId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reviews_Users_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "ServiceCategories",
            columns: new[] { "Code", "IsActive", "Name" },
            values: new object[,]
            {
                { "Carpentry", true, "Carpentry" },
                { "Electricity", true, "Electricity" },
                { "HVAC", true, "HVAC" },
                { "Other_Home_Services", true, "Other Home Services" },
                { "Plumbing", true, "Plumbing" }
            });

        migrationBuilder.InsertData(
            table: "SubCategories",
            columns: new[] { "Code", "CategoryCode", "Name" },
            values: new object[,]
            {
                { "AC_Capacitor_Repair", "HVAC", "AC Capacitor Repair" },
                { "AC_Clean_And_Wash", "HVAC", "AC Clean And Wash" },
                { "AC_Freon_Refill_1.5", "HVAC", "AC Freon Refill 1.5" },
                { "AC_Freon_Refill_2.25", "HVAC", "AC Freon Refill 2.25" },
                { "AC_Freon_Refill_3", "HVAC", "AC Freon Refill 3" },
                { "AC_Freon_Refill_5", "HVAC", "AC Freon Refill 5" },
                { "AC_Single_Install_1.5", "HVAC", "AC Single Install 1.5" },
                { "AC_Single_Install_2.25", "HVAC", "AC Single Install 2.25" },
                { "AC_Single_Install_3", "HVAC", "AC Single Install 3" },
                { "AC_Single_Install_5", "HVAC", "AC Single Install 5" },
                { "Change_Switch_Socket", "Electricity", "Change Switch Socket" },
                { "Clean_Sofa", "Other_Home_Services", "Clean Sofa" },
                { "Deep_Clean_Apartment_2Rooms", "Other_Home_Services", "Deep Clean Apartment 2Rooms" },
                { "Deep_Clean_Apartment_3Rooms", "Other_Home_Services", "Deep Clean Apartment 3Rooms" },
                { "Dismantle_And_Install_1.5", "HVAC", "Dismantle And Install 1.5" },
                { "Dismantle_And_Install_2.25", "HVAC", "Dismantle And Install 2.25" },
                { "Dismantle_And_Install_3", "HVAC", "Dismantle And Install 3" },
                { "Dismantle_And_Install_5", "HVAC", "Dismantle And Install 5" },
                { "Fix_Door_Hinges", "Carpentry", "Fix Door Hinges" },
                { "Fix_Door_Lock", "Carpentry", "Fix Door Lock" },
                { "Fix_Faucet", "Plumbing", "Fix Faucet" },
                { "Fix_Minor_Leak", "Plumbing", "Fix Minor Leak" },
                { "Fix_Short_Circuit", "Electricity", "Fix Short Circuit" },
                { "Install_Bathroom_Accessories", "Plumbing", "Install Bathroom Accessories" },
                { "Install_Bathroom_Sink", "Plumbing", "Install Bathroom Sink" },
                { "Install_Ceiling_Fan", "Electricity", "Install Ceiling Fan" },
                { "Install_Chandelier", "Electricity", "Install Chandelier" },
                { "Install_Curtains", "Carpentry", "Install Curtains" },
                { "Install_Electric_Heater", "Plumbing", "Install Electric Heater" },
                { "Install_Exhaust_Fan", "Electricity", "Install Exhaust Fan" },
                { "Install_Filter", "Plumbing", "Install Filter" },
                { "Install_Satellite_Dish", "Electricity", "Install Satellite Dish" },
                { "Install_Spotlight", "Electricity", "Install Spotlight" },
                { "Install_Toilet_Base", "Plumbing", "Install Toilet Base" },
                { "Install_Wall_Fan", "Electricity", "Install Wall Fan" },
                { "Install_Washing_Machine", "Plumbing", "Install Washing Machine" },
                { "Install_Water_Pump", "Plumbing", "Install Water Pump" },
                { "Remove_Electric_Heater", "Plumbing", "Remove Electric Heater" },
                { "Remove_Filter", "Plumbing", "Remove Filter" },
                { "Remove_Satellite_Dish", "Electricity", "Remove Satellite Dish" },
                { "Remove_Washing_Machine", "Plumbing", "Remove Washing Machine" },
                { "Shelves_Install", "Carpentry", "Shelves Install" },
                { "Toilet_Flush_Replace", "Plumbing", "Toilet Flush Replace" },
                { "Trim_Wooden_Door", "Carpentry", "Trim Wooden Door" },
                { "TV_Mount_Install", "Electricity", "TV Mount Install" },
                { "Unclog_Sink", "Plumbing", "Unclog Sink" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Bids_RequestId",
            table: "Bids",
            column: "RequestId",
            unique: true,
            filter: "\"Status\" = 'Accepted'");

        migrationBuilder.CreateIndex(
            name: "IX_Bids_RequestId_TechnicianId",
            table: "Bids",
            columns: new[] { "RequestId", "TechnicianId" },
            unique: true,
            filter: "\"Status\" IN ('Pending', 'Accepted')");

        migrationBuilder.CreateIndex(
            name: "IX_Bids_TechnicianId",
            table: "Bids",
            column: "TechnicianId");

        migrationBuilder.CreateIndex(
            name: "IX_Requests_AcceptedBidId",
            table: "Requests",
            column: "AcceptedBidId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Requests_AssignedTechnicianId",
            table: "Requests",
            column: "AssignedTechnicianId");

        migrationBuilder.CreateIndex(
            name: "IX_Requests_CategoryCode_SubCategoryCode",
            table: "Requests",
            columns: new[] { "CategoryCode", "SubCategoryCode" });

        migrationBuilder.CreateIndex(
            name: "IX_Requests_CustomerId",
            table: "Requests",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_Requests_Status_CategoryCode",
            table: "Requests",
            columns: new[] { "Status", "CategoryCode" });

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_CustomerId",
            table: "Reviews",
            column: "CustomerId");

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_RequestId",
            table: "Reviews",
            column: "RequestId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_TechnicianId",
            table: "Reviews",
            column: "TechnicianId");

        migrationBuilder.CreateIndex(
            name: "IX_SubCategories_CategoryCode_Code",
            table: "SubCategories",
            columns: new[] { "CategoryCode", "Code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Technicians_ActiveRequestId",
            table: "Technicians",
            column: "ActiveRequestId",
            unique: true,
            filter: "\"ActiveRequestId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Technicians_CategoryCode",
            table: "Technicians",
            column: "CategoryCode");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_PhoneNumber",
            table: "Users",
            column: "PhoneNumber",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Bids_Requests_RequestId",
            table: "Bids",
            column: "RequestId",
            principalTable: "Requests",
            principalColumn: "RequestId",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Bids_Technicians_TechnicianId",
            table: "Bids",
            column: "TechnicianId",
            principalTable: "Technicians",
            principalColumn: "TechnicianId",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Requests_Technicians_AssignedTechnicianId",
            table: "Requests",
            column: "AssignedTechnicianId",
            principalTable: "Technicians",
            principalColumn: "TechnicianId",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Bids_Requests_RequestId",
            table: "Bids");

        migrationBuilder.DropForeignKey(
            name: "FK_Technicians_Requests_ActiveRequestId",
            table: "Technicians");

        migrationBuilder.DropTable(
            name: "Reviews");

        migrationBuilder.DropTable(
            name: "Requests");

        migrationBuilder.DropTable(
            name: "Bids");

        migrationBuilder.DropTable(
            name: "SubCategories");

        migrationBuilder.DropTable(
            name: "Technicians");

        migrationBuilder.DropTable(
            name: "ServiceCategories");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
