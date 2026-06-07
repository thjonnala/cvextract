-- =====================================================================
-- CvExtract — Job Descriptions seed script (Azure SQL / SQL Server)
-- ---------------------------------------------------------------------
-- The EF Core migration already seeds these rows via HasData. This
-- script is provided as a standalone, idempotent alternative (e.g. for
-- DBAs or re-seeding). Safe to run multiple times.
--
-- Run with: sqlcmd -S <server>.database.windows.net -d <db> -U <user> -P <pwd> -i seed.sql
-- =====================================================================

SET NOCOUNT ON;

DECLARE @now DATETIME2 = SYSUTCDATETIME();

MERGE dbo.JobDescriptions AS target
USING (VALUES
    (
        N'full_stack_developer',
        N'Full Stack Developer',
        N'We are looking for a Full Stack Developer to build and maintain modern web applications end to end. You will develop responsive front-end interfaces in React with TypeScript and implement robust back-end services and REST APIs using C# and ASP.NET Core. You will design relational schemas and work with Azure SQL through Entity Framework Core, write automated tests, and ship features through CI/CD pipelines to Azure. Strong collaboration with designers and product managers is expected, along with attention to performance, accessibility, and security.',
        N'React, TypeScript, JavaScript, HTML, CSS, C#, .NET, ASP.NET Core, REST APIs, Entity Framework Core, Azure SQL, Git, CI/CD, Unit Testing'
    ),
    (
        N'architect',
        N'Architect',
        N'We are seeking a Software Architect to define the technical vision for our cloud platform. You will design scalable, secure, and resilient distributed systems, establish architectural standards, and guide teams on patterns such as microservices, event-driven design, and domain-driven design. You will make technology trade-off decisions, lead design reviews, and own non-functional requirements including performance, availability, observability, and cost. Deep experience with Azure services, API design, data modeling, and security is essential.',
        N'System Design, Microservices, Event-Driven Architecture, Domain-Driven Design, Azure, Cloud Architecture, API Design, Security, Scalability, Observability, Data Modeling, Infrastructure as Code'
    ),
    (
        N'engineering_manager',
        N'Engineering Manager',
        N'We are hiring an Engineering Manager to lead and grow a team of software engineers. You will be responsible for people management, coaching, hiring, and performance reviews, while partnering with product to plan and deliver a roadmap. You will run agile delivery, remove blockers, manage stakeholders, and balance technical debt against feature work. While this is a leadership role, a solid engineering background is required to guide architecture discussions and maintain technical credibility with the team.',
        N'People Management, Team Leadership, Coaching, Hiring, Agile, Scrum, Project Delivery, Stakeholder Management, Roadmap Planning, Mentoring, Communication, Software Engineering'
    )
) AS source (RoleKey, RoleDisplayName, Description, RequiredSkills)
ON target.RoleKey = source.RoleKey
WHEN MATCHED THEN
    UPDATE SET
        RoleDisplayName = source.RoleDisplayName,
        Description     = source.Description,
        RequiredSkills  = source.RequiredSkills,
        UpdatedAt       = @now
WHEN NOT MATCHED BY TARGET THEN
    INSERT (RoleKey, RoleDisplayName, Description, RequiredSkills, CreatedAt, UpdatedAt)
    VALUES (source.RoleKey, source.RoleDisplayName, source.Description, source.RequiredSkills, @now, @now);

SELECT RoleKey, RoleDisplayName FROM dbo.JobDescriptions ORDER BY Id;
