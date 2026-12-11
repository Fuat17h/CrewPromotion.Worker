using CrewPromotion.Worker.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<CrewSAPdata> CrewSAPdata { get; set; }
        public DbSet<CrewPromotion.Worker.Models.CrewPromotion> CrewPromotions { get; set; }
        public DbSet<CoachingForPromotion> CoachingForPromotions { get; set; }
        public DbSet<LineAssessmentForPromotion> LineAssessmentForPromotions { get; set; }
        public DbSet<CrewMember> CrewMembers { get; set; }
    }
}
