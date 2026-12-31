using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CityWatch.Data.Models
{
    [Keyless]
    public class RadioCheckListInActiveGuardData
    {
        public int ClientSiteId { get; set; }
        public int GuardId { get; set; }
        public string SiteName { get; set; }
        public string GuardName { get; set; }
        public string GuardLoginTime { get; set; }

        public string Address { get; set; }
        public string GPS { get; set; }


        public string TwoHrAlert { get; set; }
        public string RcStatus { get; set; }

        public int? NotificationType { get; set; }
        public string LastEvent { get; set; }
        public int IsEnabled { get; set; }
        public int? StatusId{ get; set; }
        public string GpsCoordinates { get; set; }
        public string EnabledAddress { get; set; }
        public int? PlayDuressAlarm { get; set; }
        public string LoginTimeZone { get; set; }
        public string State { get; set; }
        public string TourMode { get; set; }

        /// <summary>The guard's own mobile, only when it is one of the phone numbers shown in SiteName.</summary>
        [NotMapped]
        public string GuardPhoneInSiteName { get; set; }
    }
}
