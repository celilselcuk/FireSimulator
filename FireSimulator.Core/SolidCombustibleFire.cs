using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class SolidCombustibleFire :FireType
    {
        public override string Name => "Class A - Solid Combustible";
        public override double SpreadMultiplier => 1;
    }
}
