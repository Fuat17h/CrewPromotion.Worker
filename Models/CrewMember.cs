using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace CrewPromotion.Worker.Models
{
    public class CrewMember
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public string? EmployeeId { get; set; }
        public string? Email { get; set; }
        public Role Role { get; set; }
        public string? Position { get; set; }
        [ForeignKey("UnitLeader")]
        public long? UnitLeaderId { get; set; }
        [ForeignKey("Manager")]
        public long? ManagerId { get; set; }
        [ForeignKey("TeamLeader")]
        public long? TeamLeaderId { get; set; }
        [ForeignKey("Director")]
        public long? DirectorId { get; set; }

        [ForeignKey("VP")]
        public long? VPId { get; set; }

        public virtual CrewMember TeamLeader { get; set; }
        public virtual CrewMember UnitLeader { get; set; }
        public virtual CrewMember Manager { get; set; }
        public virtual CrewMember Director { get; set; }
        public virtual CrewMember VP { get; set; }
        public bool IsActive { get; set; }

        public DateTime? CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? DeactivatedAt { get; set; }
    }

    public enum Role
    {
        [Description("Cabin Crew")]
        CabinCrew = 1,
        [Description("Team Leader")]
        TeamLeader,
        [Description("Unit Leader")]
        UnitLeader,
        [Description("Manager")]
        Manager,
        [Description("Director")]
        Director,
        [Description("VP")]
        VP
    }
}
