using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CvExtract.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JobDescriptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RoleDisplayName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    RequiredSkills = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobDescriptions", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "JobDescriptions",
                columns: new[] { "Id", "CreatedAt", "Description", "RequiredSkills", "RoleDisplayName", "RoleKey", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "We are looking for a Full Stack Developer to build and maintain modern web applications end to end. You will develop responsive front-end interfaces in React with TypeScript and implement robust back-end services and REST APIs using C# and ASP.NET Core. You will design relational schemas and work with Azure SQL through Entity Framework Core, write automated tests, and ship features through CI/CD pipelines to Azure. Strong collaboration with designers and product managers is expected, along with attention to performance, accessibility, and security.", "React, TypeScript, JavaScript, HTML, CSS, C#, .NET, ASP.NET Core, REST APIs, Entity Framework Core, Azure SQL, Git, CI/CD, Unit Testing", "Full Stack Developer", "full_stack_developer", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "We are seeking a Software Architect to define the technical vision for our cloud platform. You will design scalable, secure, and resilient distributed systems, establish architectural standards, and guide teams on patterns such as microservices, event-driven design, and domain-driven design. You will make technology trade-off decisions, lead design reviews, and own non-functional requirements including performance, availability, observability, and cost. Deep experience with Azure services, API design, data modeling, and security is essential.", "System Design, Microservices, Event-Driven Architecture, Domain-Driven Design, Azure, Cloud Architecture, API Design, Security, Scalability, Observability, Data Modeling, Infrastructure as Code", "Architect", "architect", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "We are hiring an Engineering Manager to lead and grow a team of software engineers. You will be responsible for people management, coaching, hiring, and performance reviews, while partnering with product to plan and deliver a roadmap. You will run agile delivery, remove blockers, manage stakeholders, and balance technical debt against feature work. While this is a leadership role, a solid engineering background is required to guide architecture discussions and maintain technical credibility with the team.", "People Management, Team Leadership, Coaching, Hiring, Agile, Scrum, Project Delivery, Stakeholder Management, Roadmap Planning, Mentoring, Communication, Software Engineering", "Engineering Manager", "engineering_manager", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_JobDescriptions_RoleKey",
                table: "JobDescriptions",
                column: "RoleKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobDescriptions");
        }
    }
}
