using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Furniture : OpenFloor
    {
        public Furniture() : base(0.8, 225)
        {
        }
        public override int MonetaryCost
        {
            get { return 1000; }
        }
    }
}
