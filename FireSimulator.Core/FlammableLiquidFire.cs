using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class FlammableLiquidFire : FireType
    {
        public override string Name => "Class B - Flammable liquid";
        public override double SpreadMultiplier => 1.5;
    }
}
