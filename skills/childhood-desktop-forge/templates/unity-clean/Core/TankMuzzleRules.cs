namespace WindowStrike.Gameplay
{
    /// <summary>
    /// The single-input rule every treaded tank obeys: one direction group, and
    /// that group points the gun. There is no second aiming input - no mouse
    /// aim, no second set of keys, no turret that swings round while the hull
    /// sits still. Drive up and the muzzle is up; let go and the muzzle stays
    /// where it was, which is the only reason your last turn matters.
    ///
    /// Pure math, no Unity types, so the rule is covered by tests and can be
    /// shared by the player, the bot and any driving enemy.
    /// </summary>
    public static class TankMuzzleRules
    {
        /// <summary>Dot product above which a target counts as "in front of
        /// the gun" for a four-axis tank: about 25 degrees of slack.</summary>
        public const float FrontDot = 0.9f;

        /// <summary>
        /// Where the muzzle points after this frame's drive input.
        /// </summary>
        /// <param name="muzzleX">Current muzzle direction, -1/0/1 per axis.</param>
        /// <param name="muzzleY">Current muzzle direction, -1/0/1 per axis.</param>
        /// <param name="driveX">This frame's drive input, already axis-snapped.</param>
        /// <param name="driveY">This frame's drive input, already axis-snapped.</param>
        /// <param name="outX">New muzzle direction, one axis only.</param>
        /// <param name="outY">New muzzle direction, one axis only.</param>
        /// <remarks>
        /// Driving wins over the old muzzle, and standing still changes nothing:
        /// a stopped tank keeps the last heading it drove. That is the whole
        /// rule, and it is deliberately impossible to set the muzzle any other
        /// way - an independent aim would break the one input group.
        /// </remarks>
        public static void MuzzleAfter(
            float muzzleX,
            float muzzleY,
            float driveX,
            float driveY,
            out float outX,
            out float outY)
        {
            var hasDrive = driveX != 0f || driveY != 0f;
            if (hasDrive)
            {
                // Four axes only: a diagonal drive input (a raw stick read
                // before snapping) collapses to its dominant side rather than
                // producing a diagonal barrel.
                if (driveX != 0f && driveY != 0f)
                {
                    if (Abs(driveX) >= Abs(driveY))
                    {
                        outX = Sign(driveX);
                        outY = 0f;
                    }
                    else
                    {
                        outX = 0f;
                        outY = Sign(driveY);
                    }

                    return;
                }

                outX = driveX == 0f ? 0f : Sign(driveX);
                outY = driveY == 0f ? 0f : Sign(driveY);
                return;
            }

            if (muzzleX != 0f || muzzleY != 0f)
            {
                // The retained heading is sanitised too. It should never arrive
                // diagonal, but returning one would break the four-axis promise
                // silently, so the same dominant-side rule applies.
                if (muzzleX != 0f && muzzleY != 0f)
                {
                    if (Abs(muzzleX) >= Abs(muzzleY))
                    {
                        outX = Sign(muzzleX);
                        outY = 0f;
                    }
                    else
                    {
                        outX = 0f;
                        outY = Sign(muzzleY);
                    }

                    return;
                }

                outX = muzzleX;
                outY = muzzleY;
                return;
            }

            // A tank that has never driven still needs a barrel: point it up,
            // the direction every classic arena spawns facing.
            outX = 0f;
            outY = 1f;
        }

        /// <summary>
        /// Is <paramref name="toX"/>,<paramref name="toY"/> roughly in front of
        /// the muzzle? Only used by the bot, which must not be able to shoot
        /// better than a person: a diagonal target is not "in front", so the bot
        /// has to drive onto that lane first, exactly like the player.
        /// </summary>
        public static bool PointsAt(
            float muzzleX,
            float muzzleY,
            float toX,
            float toY,
            float minDot = FrontDot)
        {
            var length = (float)System.Math.Sqrt(toX * toX + toY * toY);
            if (length <= 0.0001f)
            {
                return false;
            }

            var nx = toX / length;
            var ny = toY / length;
            var dot = muzzleX * nx + muzzleY * ny;
            return dot >= minDot;
        }

        /// <summary>
        /// Is the target inside the muzzle's lane? This is the firing test a
        /// treaded tank actually uses, and it is looser than
        /// <see cref="PointsAt"/> on purpose: a shell travels down a lane with a
        /// finite width, so a target sitting just off the barrel's centre line
        /// still gets hit. The lane is the aim - the angle is not.
        /// </summary>
        /// <param name="tolerance">Half the lane's width in world units. A hull
        /// roughly 0.7 wide plus a shell's radius misses at about 0.45, so keep
        /// this at or under 0.5.</param>
        public static bool LaneCovers(
            float muzzleX,
            float muzzleY,
            float toX,
            float toY,
            float tolerance)
        {
            if (muzzleX == 0f && muzzleY == 0f)
            {
                return false;
            }

            if (Abs(muzzleX) >= Abs(muzzleY))
            {
                return Abs(toY) <= tolerance
                       && toX != 0f
                       && (toX > 0f) == (muzzleX > 0f);
            }

            return Abs(toX) <= tolerance
                   && toY != 0f
                   && (toY > 0f) == (muzzleY > 0f);
        }

        private static float Abs(float value)
        {
            return value < 0f ? -value : value;
        }

        private static float Sign(float value)
        {
            return value > 0f ? 1f : -1f;
        }
    }
}
