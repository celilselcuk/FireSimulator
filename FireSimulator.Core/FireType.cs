using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public abstract class FireType
    {
        public abstract string Name { get; }
        public abstract double SpreadMultiplier { get; }
    }
}
