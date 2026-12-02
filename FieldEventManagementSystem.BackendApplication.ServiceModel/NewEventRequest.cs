using FieldEventManagementSystem.DomainModel;
using System;
using System.Collections.Generic;
using System.Text;

namespace FieldEventManagementSystem.BackendApplication.ServiceModel
{
    public class NewEventRequest
    {
        public Guid EventId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public Coordinates Coordinates { get; set; } = null!;
        public string Address { get; set; } = null!;
        public EventSource EventSource { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }

    public class Coordinates
    {
        public double X { get; set; }
        public double Y { get; set; }
    }
}
