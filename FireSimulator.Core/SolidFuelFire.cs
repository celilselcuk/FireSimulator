using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class SolidFuelFire :FireType
    {
        public override string Name => "Class A - Solid fuel";
        public override double SpreadMultiplier => 1;
    }
}
