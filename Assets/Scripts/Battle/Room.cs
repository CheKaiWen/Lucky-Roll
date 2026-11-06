using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// One fixed room: 18 by 9 floor tiles inside a one-tile wall, with a two-tile door at the
    /// top. One world unit is one tile, so a 320x180 view shows the whole room.
    /// </summary>
    public class Room
    {
        public const float HalfWidth = 9f;
        public const float HalfHeight = 4.5f;
        public static readonly Vector2 PlayerStart = new Vector2(0f, -3.5f);

        const int Columns = 18;
        const int Rows = 9;
        const float ExitY = 4.65f;
        const float DoorHalfWidth = 1f;
        const float SpawnClearance = 1.5f;
        const char BlockMark = '#';

        static readonly string[] Empty =
        {
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
            "..................",
        };

        static readonly string[][] Layouts =
        {
            new[]
            {
                "..................",
                "..................",
                "...##........##...",
                "..................",
                "..................",
                "..................",
                "...##........##...",
                "..................",
                "..................",
            },
            new[]
            {
                "..................",
                "..................",
                "..................",
                ".......####.......",
                ".......#..#.......",
                ".......####.......",
                "..................",
                "..................",
                "..................",
            },
            new[]
            {
                "..................",
                "....#........#....",
                "....#........#....",
                "..................",
                "........##........",
                "..................",
                "....#........#....",
                "....#........#....",
                "..................",
            },
        };

        readonly GameObject root;
        readonly string[] layout;
        readonly SpriteRenderer door;
        readonly GameObject doorBlocker;
        readonly Sprite openDoor;

        public Room(LevelRules region, int layoutIndex, bool boss)
        {
            root = new GameObject("Room");
            layout = boss ? Empty : Layouts[layoutIndex % Layouts.Length];
            string art = $"room/{region.id}_";

            BuildFloor(art, region);
            BuildWalls(art);
            BuildBlocks(art);

            var doorObject = new GameObject("Door");
            doorObject.transform.SetParent(root.transform);
            doorObject.transform.position = new Vector3(0f, HalfHeight + 0.5f, 0f);
            door = Greybox.AddSprite(doorObject, Art.Get(art + "door_closed"), Color.white, 2);
            openDoor = Art.Get(art + "door_open");

            doorBlocker = AddCollider(new Vector2(0f, HalfHeight + 0.5f), new Vector2(DoorHalfWidth * 2f, 1f));
            AddCollider(new Vector2(0f, HalfHeight + 1.5f), new Vector2(DoorHalfWidth * 2f, 1f));
        }

        public void OpenDoor()
        {
            door.sprite = openDoor;
            Object.Destroy(doorBlocker);
        }

        public bool IsAtExit(Vector2 position)
        {
            return position.y >= ExitY && Mathf.Abs(position.x) < DoorHalfWidth;
        }

        /// <summary>True when an enemy can appear here without landing in a block.</summary>
        public bool IsOpen(Vector2 point)
        {
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    bool block = layout[row][column] == BlockMark;
                    if (block && Vector2.Distance(CellCenter(column, row), point) < SpawnClearance) return false;
                }
            }
            return true;
        }

        public void Destroy()
        {
            Object.Destroy(root);
        }

        static Vector2 CellCenter(int column, int row)
        {
            return new Vector2(column - HalfWidth + 0.5f, HalfHeight - 0.5f - row);
        }

        void BuildFloor(string art, LevelRules region)
        {
            Sprite[] floors = { Art.Get(art + "floor_0"), Art.Get(art + "floor_1") };
            Sprite decor = Art.Get(art + "decor");
            bool decorOnFloor = region.id == "japan";

            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    Vector2 position = CellCenter(column, row);
                    AddTile(position, floors[(column + row) % 2], 0);
                    if (decorOnFloor && (column * 7 + row * 13) % 11 == 0) AddTile(position, decor, 1);
                }
            }
        }

        void BuildWalls(string art)
        {
            Sprite wall = Art.Get(art + "wall");
            Sprite decor = Art.Get(art + "decor");

            for (int column = -1; column <= Columns; column++)
            {
                float x = column - HalfWidth + 0.5f;
                bool doorway = Mathf.Abs(x) < DoorHalfWidth;
                if (!doorway)
                {
                    AddTile(new Vector2(x, HalfHeight + 0.5f), wall, 1);
                    if (column % 4 == 1) AddTile(new Vector2(x, HalfHeight + 0.5f), decor, 2);
                }
                AddTile(new Vector2(x, -HalfHeight - 0.5f), wall, 1);
            }

            for (int row = 0; row < Rows; row++)
            {
                float y = HalfHeight - 0.5f - row;
                AddTile(new Vector2(-HalfWidth - 0.5f, y), wall, 1);
                AddTile(new Vector2(HalfWidth + 0.5f, y), wall, 1);
            }

            float topLength = HalfWidth - DoorHalfWidth + 1f;
            float topX = DoorHalfWidth + topLength / 2f;
            AddCollider(new Vector2(-topX, HalfHeight + 0.5f), new Vector2(topLength, 1f));
            AddCollider(new Vector2(topX, HalfHeight + 0.5f), new Vector2(topLength, 1f));
            AddCollider(new Vector2(0f, -HalfHeight - 0.5f), new Vector2(HalfWidth * 2f + 2f, 1f));
            AddCollider(new Vector2(-HalfWidth - 0.5f, 0f), new Vector2(1f, HalfHeight * 2f + 2f));
            AddCollider(new Vector2(HalfWidth + 0.5f, 0f), new Vector2(1f, HalfHeight * 2f + 2f));
        }

        void BuildBlocks(string art)
        {
            Sprite block = Art.Get(art + "block");

            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    if (layout[row][column] != BlockMark) continue;
                    Vector2 position = CellCenter(column, row);
                    AddTile(position, block, 3);
                    AddCollider(position, Vector2.one);
                }
            }
        }

        void AddTile(Vector2 position, Sprite sprite, int sortingOrder)
        {
            var tile = new GameObject("Tile");
            tile.transform.SetParent(root.transform);
            tile.transform.position = position;
            Greybox.AddSprite(tile, sprite, Color.white, sortingOrder);
        }

        GameObject AddCollider(Vector2 position, Vector2 size)
        {
            var solid = new GameObject("Solid");
            solid.transform.SetParent(root.transform);
            solid.transform.position = position;
            solid.AddComponent<BoxCollider2D>().size = size;
            return solid;
        }
    }
}
