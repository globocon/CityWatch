using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CityWatch.Data.Models
{
    /// <summary>
    /// P9 Issue 33 (steps 4-5): an allowance picked for one roster shift. One row per shift + allowance
    /// (unique - the same allowance only once per shift). Amounts are not stored; they are worked out from
    /// the Allowances master by RosterAllowanceHelper. Table created by DbScript 390.
    /// No navigation back to RosterSchedule on purpose, so RosterSchedule JSON stays as it was.
    /// </summary>
    [Table("RosterScheduleAllowances")]
    public class RosterScheduleAllowance
    {
        [Key]
        public int Id { get; set; }

        public int RosterScheduleId { get; set; }

        public int AllowanceId { get; set; }

        [ForeignKey("AllowanceId")]
        public virtual Allowance Allowance { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}
