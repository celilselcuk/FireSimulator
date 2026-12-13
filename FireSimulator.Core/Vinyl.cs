using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class Vinyl : OpenFloor
    {
        public Vinyl() : base(0.3, 250, 8)
        {
        }
        public override int MonetaryCost
        {
            get { return 100; }
        }
    }
}
