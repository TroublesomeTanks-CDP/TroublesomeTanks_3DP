using System.Collections.Generic;
using Tankontroller.World;
using Tankontroller.World.Shapes;

namespace Tankontroller.Managers
{
    /// <summary>
    /// One tank's part in the tank-against-tank check for a frame
    /// </summary>
    internal readonly struct TankMove
    {
        /// <summary> The tank's transform, already moved and resolved against walls for this frame </summary>
        public Transform Transform { get; }

        /// <summary> The tank's collision shape. It must be owned by Transform. </summary>
        public CollisionShape Shape { get; }

        /// <summary> Where the tank was at the end of the last frame, which its move is undone to </summary>
        public TankPlacement StartOfFrame { get; }

        public TankMove(Transform pTransform, CollisionShape pShape, TankPlacement pStartOfFrame)
        {
            Transform = pTransform;
            Shape = pShape;
            StartOfFrame = pStartOfFrame;
        }
    }

    /// <summary>
    /// Static class responsible for stopping tanks ending a frame inside each other.
    /// Works on transforms and collision shapes rather than Tanks so that the logic can be unit tested.
    /// </summary>
    internal static class TankCollisionResolver
    {
        /// <summary>
        /// Undoes the move of every tank that overlaps another tank, putting it back to its start of frame placement.
        /// <br></br>
        /// All tanks are checked against each other before any are moved, so the result does not depend on the order
        /// of the list. Putting a tank back can leave it overlapping a tank that moved into the space it left, so the
        /// check is repeated until nothing changes. A tank already at its start of frame placement is never moved, which
        /// means tanks that started the frame overlapping are left alone, and the repeats always come to an end.
        /// </summary>
        public static void UndoOverlappingMoves(IReadOnlyList<TankMove> pTanks)
        {
            bool[] isUndone = new bool[pTanks.Count];

            // Each round undoes at least one tank or stops, so there can be no more rounds than tanks.
            for (int round = 0; round < pTanks.Count; round++)
            {
                List<int> tanksToUndo = new List<int>();
                for (int i = 0; i < pTanks.Count; i++)
                {
                    if (!isUndone[i] && !IsAtStartOfFrame(pTanks[i]) && IsOverlappingAnotherTank(pTanks, i))
                    {
                        tanksToUndo.Add(i);
                    }
                }

                if (tanksToUndo.Count == 0)
                {
                    return;
                }

                foreach (int i in tanksToUndo)
                {
                    pTanks[i].Transform.Position = pTanks[i].StartOfFrame.Position;
                    pTanks[i].Transform.Rotation = pTanks[i].StartOfFrame.Rotation;
                    isUndone[i] = true;
                }
            }
        }

        /// <returns> True if the tank has not moved or turned since the start of the frame </returns>
        private static bool IsAtStartOfFrame(TankMove pTank)
        {
            return pTank.Transform.Position == pTank.StartOfFrame.Position
                && pTank.Transform.Rotation == pTank.StartOfFrame.Rotation;
        }

        /// <returns> True if the tank at pIndex overlaps any other tank in the list </returns>
        private static bool IsOverlappingAnotherTank(IReadOnlyList<TankMove> pTanks, int pIndex)
        {
            for (int i = 0; i < pTanks.Count; i++)
            {
                if (i != pIndex && pTanks[pIndex].Shape.Intersects(pTanks[i].Shape).HasCollided)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
