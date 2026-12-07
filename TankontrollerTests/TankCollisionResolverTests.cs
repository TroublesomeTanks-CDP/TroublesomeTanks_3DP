using Microsoft.Xna.Framework;
using Tankontroller.Managers;
using Tankontroller.World;
using Tankontroller.World.Shapes;
using Assert = Xunit.Assert;

namespace TankontrollerTests
{
    /// <summary>
    /// Tests for undoing the moves of tanks that end a frame overlapping each other.
    /// Tanks are 60 long along x and 40 wide along y, so two unrotated tanks on the same row touch when their
    /// centres are 60 apart.
    /// </summary>
    public class TankCollisionResolverTests
    {
        private const float TANK_LENGTH = 60f;
        private const float TANK_WIDTH = 40f;

        #region Helpers

        /// <summary> Makes a tank that started the frame at pStart and has moved to pEnd </summary>
        private static TankMove CreateMovedTank(Vector2 pStart, Vector2 pEnd, float pStartRotation = 0f, float pEndRotation = 0f)
        {
            Transform transform = new(pEnd, pEndRotation);
            RectangleOrientedShape shape = new(transform, new Vector2(TANK_LENGTH, TANK_WIDTH));
            return new TankMove(transform, shape, new TankPlacement(pStart, pStartRotation));
        }

        private static TankMove CreateStillTank(Vector2 pPosition)
        {
            return CreateMovedTank(pPosition, pPosition);
        }

        #endregion

        [Fact]
        public void UndoOverlappingMoves_NoOverlap_KeepsEveryMove()
        {
            TankMove first = CreateMovedTank(new Vector2(0f, 0f), new Vector2(2f, 0f));
            TankMove second = CreateMovedTank(new Vector2(200f, 0f), new Vector2(198f, 0f));

            TankCollisionResolver.UndoOverlappingMoves(new List<TankMove> { first, second });

            Assert.Equal(new Vector2(2f, 0f), first.Transform.Position);
            Assert.Equal(new Vector2(198f, 0f), second.Transform.Position);
        }

        [Fact]
        public void UndoOverlappingMoves_DrivingIntoAStillTank_UndoesOnlyTheMovingTank()
        {
            TankMove mover = CreateMovedTank(new Vector2(0f, 0f), new Vector2(62f, 0f));
            TankMove still = CreateStillTank(new Vector2(120f, 0f));

            TankCollisionResolver.UndoOverlappingMoves(new List<TankMove> { mover, still });

            Assert.Equal(new Vector2(0f, 0f), mover.Transform.Position);
            Assert.Equal(new Vector2(120f, 0f), still.Transform.Position);
        }

        [Fact]
        public void UndoOverlappingMoves_TurningIntoAnotherTank_UndoesTheTurnToo()
        {
            TankMove turner = CreateMovedTank(new Vector2(0f, 0f), new Vector2(0f, 0f), 0f, 0.5f);
            TankMove still = CreateStillTank(new Vector2(61f, 0f));

            TankCollisionResolver.UndoOverlappingMoves(new List<TankMove> { turner, still });

            Assert.Equal(0f, turner.Transform.Rotation);
            Assert.False(turner.Shape.Intersects(still.Shape).HasCollided);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void UndoOverlappingMoves_TwoTanksDrivingIntoEachOther_UndoesBothWhateverTheListOrder(bool pReverseOrder)
        {
            TankMove left = CreateMovedTank(new Vector2(0f, 0f), new Vector2(5f, 0f));
            TankMove right = CreateMovedTank(new Vector2(65f, 0f), new Vector2(60f, 0f));
            List<TankMove> tanks = pReverseOrder ? new() { right, left } : new() { left, right };

            TankCollisionResolver.UndoOverlappingMoves(tanks);

            Assert.Equal(new Vector2(0f, 0f), left.Transform.Position);
            Assert.Equal(new Vector2(65f, 0f), right.Transform.Position);
            Assert.False(left.Shape.Intersects(right.Shape).HasCollided);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void UndoOverlappingMoves_UndoneTankBlocksATankThatMovedIntoItsSpace_UndoesThatTankTooWhateverTheListOrder(bool pReverseOrder)
        {
            // The front tank drives into a still tank and is undone, back into the space the rear tank has just
            // driven into, so the rear tank must be undone as well.
            TankMove still = CreateStillTank(new Vector2(130f, 0f));
            TankMove front = CreateMovedTank(new Vector2(65f, 0f), new Vector2(75f, 0f));
            TankMove rear = CreateMovedTank(new Vector2(0f, 0f), new Vector2(10f, 0f));
            List<TankMove> tanks = pReverseOrder ? new() { rear, front, still } : new() { still, front, rear };

            TankCollisionResolver.UndoOverlappingMoves(tanks);

            Assert.Equal(new Vector2(130f, 0f), still.Transform.Position);
            Assert.Equal(new Vector2(65f, 0f), front.Transform.Position);
            Assert.Equal(new Vector2(0f, 0f), rear.Transform.Position);
        }

        [Fact]
        public void UndoOverlappingMoves_TanksThatStartedOverlapping_AreLeftWhereTheyAre()
        {
            TankMove first = CreateStillTank(new Vector2(0f, 0f));
            TankMove second = CreateStillTank(new Vector2(30f, 0f));

            TankCollisionResolver.UndoOverlappingMoves(new List<TankMove> { first, second });

            Assert.Equal(new Vector2(0f, 0f), first.Transform.Position);
            Assert.Equal(new Vector2(30f, 0f), second.Transform.Position);
        }

        [Fact]
        public void UndoOverlappingMoves_TankMovingAwayFromATankItStartedInside_KeepsItsMove()
        {
            // Only moves that end overlapping are undone, so a tank already stuck in another can still leave it.
            TankMove leaving = CreateMovedTank(new Vector2(30f, 0f), new Vector2(65f, 0f));
            TankMove still = CreateStillTank(new Vector2(0f, 0f));

            TankCollisionResolver.UndoOverlappingMoves(new List<TankMove> { leaving, still });

            Assert.Equal(new Vector2(65f, 0f), leaving.Transform.Position);
        }

        [Fact]
        public void UndoOverlappingMoves_NoTanks_DoesNothing()
        {
            TankCollisionResolver.UndoOverlappingMoves(new List<TankMove>());
        }
    }
}
