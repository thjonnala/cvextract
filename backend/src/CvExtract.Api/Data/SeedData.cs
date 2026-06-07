using CvExtract.Api.Entities;

namespace CvExtract.Api.Data;

/// <summary>
/// Canonical job descriptions seeded into the database. Used both by the EF Core migration
/// (via <c>HasData</c>) and by in-memory startup seeding, so the data is identical either way.
/// </summary>
public static class SeedData
{
    // Fixed timestamp so HasData produces a deterministic migration (no DateTime.Now allowed).
    private static readonly DateTime SeededAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static IReadOnlyList<JobDescription> JobDescriptions { get; } =
    [
        new JobDescription
        {
            Id = 1,
            RoleKey = "full_stack_developer",
            RoleDisplayName = "Full Stack Developer",
            Description =
                "We are looking for a Full Stack Developer to build and maintain modern web " +
                "applications end to end. You will develop responsive front-end interfaces in " +
                "React with TypeScript and implement robust back-end services and REST APIs using " +
                "C# and ASP.NET Core. You will design relational schemas and work with Azure SQL " +
                "through Entity Framework Core, write automated tests, and ship features through " +
                "CI/CD pipelines to Azure. Strong collaboration with designers and product managers " +
                "is expected, along with attention to performance, accessibility, and security.",
            RequiredSkills =
                "React, TypeScript, JavaScript, HTML, CSS, C#, .NET, ASP.NET Core, REST APIs, " +
                "Entity Framework Core, Azure SQL, Git, CI/CD, Unit Testing",
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt,
        },
        new JobDescription
        {
            Id = 2,
            RoleKey = "architect",
            RoleDisplayName = "Architect",
            Description =
                "We are seeking a Software Architect to define the technical vision for our cloud " +
                "platform. You will design scalable, secure, and resilient distributed systems, " +
                "establish architectural standards, and guide teams on patterns such as " +
                "microservices, event-driven design, and domain-driven design. You will make " +
                "technology trade-off decisions, lead design reviews, and own non-functional " +
                "requirements including performance, availability, observability, and cost. Deep " +
                "experience with Azure services, API design, data modeling, and security is essential.",
            RequiredSkills =
                "System Design, Microservices, Event-Driven Architecture, Domain-Driven Design, " +
                "Azure, Cloud Architecture, API Design, Security, Scalability, Observability, " +
                "Data Modeling, Infrastructure as Code",
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt,
        },
        new JobDescription
        {
            Id = 3,
            RoleKey = "engineering_manager",
            RoleDisplayName = "Engineering Manager",
            Description =
                "We are hiring an Engineering Manager to lead and grow a team of software engineers. " +
                "You will be responsible for people management, coaching, hiring, and performance " +
                "reviews, while partnering with product to plan and deliver a roadmap. You will run " +
                "agile delivery, remove blockers, manage stakeholders, and balance technical debt " +
                "against feature work. While this is a leadership role, a solid engineering " +
                "background is required to guide architecture discussions and maintain technical " +
                "credibility with the team.",
            RequiredSkills =
                "People Management, Team Leadership, Coaching, Hiring, Agile, Scrum, Project Delivery, " +
                "Stakeholder Management, Roadmap Planning, Mentoring, Communication, Software Engineering",
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt,
        },
    ];
}
