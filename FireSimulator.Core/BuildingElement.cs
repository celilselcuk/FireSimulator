using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
using System.Text;

namespace FireSimulator.Core
{
    public abstract class BuildingElement
    {
        public abstract double Flammability { get; }
        public virtual double IgnitionTemperature { get { return 180; } }
        public abstract int BurnDuration { get; }
        public virtual int MonetaryCost { get { return 0; } }
        public virtual bool canBePassedThrough
        {
            get { return true; }
        }

        public virtual bool canIgnite()
        {
            return Flammability > 0;
        }

        public virtual void Expose(double temp)
        {
        }
    }
}
