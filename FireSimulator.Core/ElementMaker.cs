using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public static class ElementMaker
    {
        public static BuildingElement CreateElement(char symbol) 
        {
            switch (symbol) 
            {
                case '#':
                    return new Wall();
                case 'F':
                    return new FireDoor(60);
                case '.':
                    return new OpenFloor(0.4);
                case 'C':
                    return new Carpet();
                case 'V':
                    return new Vinyl();
                case 'U':
                    return new Furniture();
                case 'D':
                    return new Door();
                case 'E':
                    return new Exit();
                case 'S':
                    return new Stairwell();
                case 'K':
                    return new Kitchen(0.3);
                case 'T':
                    return new ElectricalObject();
                case '_':
                    return new Outside();
                default:
                    throw new ArgumentException($"Unknown symbol has been used: {symbol}");
            }
        }
    }
}
