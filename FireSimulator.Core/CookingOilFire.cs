using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class CookingOilFire : FireType
    {
        public override string Name => "Class F - Cooking oil";
        public override double SpreadMultiplier => 1.15;
    }
}
