using System;

namespace WindowStrike.Gameplay
{
    /// <summary>Optional four-way heading with explicit tie priority and retained rest direction.</summary>
    public enum Heading { Up, Right, Down, Left }

    public static class CardinalHeading
    {
        public static Heading Resolve(Heading previous, float x, float y, bool preferHorizontal)
        {
            if (x == 0 && y == 0)
            {
                return previous;
            }

            var horizontal = Math.Abs(x);
            var vertical = Math.Abs(y);
            if (horizontal > vertical || (horizontal == vertical && preferHorizontal))
            {
                return x > 0 ? Heading.Right : Heading.Left;
            }

            return y > 0 ? Heading.Up : Heading.Down;
        }
    }
}
