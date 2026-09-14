using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public abstract class BuildingElement
    {
        public abstract double Flammability { get; }

        public abstract int BurnDuration { get; }

        public virtual bool canBePassedThrough
        {
            get { return true; }
        }

        public virtual bool canIgnite()
        {
            return Flammability > 0;
        }

        public virtual void Expose()
        {
        }
    }
}
