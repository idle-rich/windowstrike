using System;

namespace WindowStrike.Desktop
{
    /// <summary>
    /// A rectangle expressed in physical desktop pixels. The origin is the
    /// top-left corner of the primary display and the right/bottom edges are exclusive.
    /// </summary>
    public readonly struct PixelRect : IEquatable<PixelRect>
    {
        public PixelRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int X { get; }

        public int Y { get; }

        public int Width { get; }

        public int Height { get; }

        public int Right => X + Width;

        public int Bottom => Y + Height;

        public bool IsValid => Width > 0 && Height > 0;

        public bool Contains(PixelRect other)
        {
            return IsValid
                && other.IsValid
                && other.X >= X
                && other.Y >= Y
                && other.Right <= Right
                && other.Bottom <= Bottom;
        }

        public bool HorizontallyOverlaps(int left, int right)
        {
            return IsValid && right > X && left < Right;
        }

        public bool Equals(PixelRect other)
        {
            return X == other.X
                && Y == other.Y
                && Width == other.Width
                && Height == other.Height;
        }

        public override bool Equals(object obj)
        {
            return obj is PixelRect other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = X;
                hashCode = (hashCode * 397) ^ Y;
                hashCode = (hashCode * 397) ^ Width;
                hashCode = (hashCode * 397) ^ Height;
                return hashCode;
            }
        }

        public override string ToString()
        {
            return $"({X}, {Y}, {Width}, {Height})";
        }

        public static bool operator ==(PixelRect left, PixelRect right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(PixelRect left, PixelRect right)
        {
            return !left.Equals(right);
        }
    }
}
