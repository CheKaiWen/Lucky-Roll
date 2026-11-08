using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// One fixed room: 36 by 18 floor tiles inside a one-tile wall, with a door at the middle of the
    /// top. One world unit is one tile. A region with a painted backdrop draws that instead of
    /// tiles; the walls and layouts stay the same.
    /// </summary>
    public class Room
    {
        public const float HalfWidth = 18f;
        public const float HalfHeight = 9f;
        public const int OpenLayout = 0;
        public const int PillarsLayout = 1;
        public const int CenterLayout = 2;
        public const int SplitLayout = 3;
        public const int MarketLayout = 4;
        public const int ScatterLayout = 5;
        public const int BossLayout = 6;
        public static readonly Vector2 PlayerStart = new Vector2(0f, -7f);

        const int Columns = 36;
        const int Rows = 18;
        const float ExitY = HalfHeight + 0.15f;
        const float TileDoorHalfWidth = 1f;
        const float PaintedDoorHalfWidth = 2.4f;
        const float TileViewMargin = 2f;
        const float TileViewTopMargin = 3f;
        const float PropSize = 0.9f;
        const float SpawnClearance = 1.5f;
        const char BlockMark = '#';
        const char LowMark = '=';
        const char FeatureMark = 'o';
        const char MireMark = '~';
        const float MireSpeed = 0.55f;
        const int ObstacleOrder = 3;
        const int MireOrder = 1;

        // Where the night market painting sits: its floor is 1330 by 665 pixels, which is the
        // room's 36 by 18 tiles at this scale, and (836, 507) is the middle of that floor.
        const float BackdropPixelsPerUnit = 36.95f;
        static readonly Vector2 FloorCenterPixel = new Vector2(836f, 507f);

        // Painted things, in pixels from the image's top left.
        static readonly Rect CratePixels = Rect.MinMaxRect(1404f, 781f, 1446f, 826f);
        static readonly Rect LeftGatePixels = Rect.MinMaxRect(740f, 40f, 836f, 157f);
        static readonly Rect RightGatePixels = Rect.MinMaxRect(836f, 40f, 930f, 157f);
        static readonly Rect PaintedStackPixels = Rect.MinMaxRect(1404f, 760f, 1500f, 840f);

        const float GateOpenWidth = 0.22f;
        static readonly Color GateLight = new Color(1f, 0.8f, 0.4f);

        // Six layouts shared by every region, each drawn as a mirrored half. Walls stay short and
        // convex, and the door and the player's start stay clear, so nothing needs real pathfinding.
        // '#' is a wall, '=' a low barrier, 'o' the land's feature and '~' slow ground.
        static readonly string[][] Layouts =
        {
            // Open
            new[]
            {
                "....................................",
                "....................................",
                "....................................",
                "......##......o......o......##......",
                "......##....................##......",
                "....................................",
                "...~~~........................~~~...",
                "...~~~.......o........o.......~~~...",
                ".............##......##.............",
                ".............##......##.............",
                "....................................",
                "......====................====......",
                "....................................",
                "......##....................##......",
                "......##.....o........o.....##......",
                "....................................",
                "....................................",
                "....................................",
            },
            // Pillars
            new[]
            {
                "....................................",
                "....................................",
                "....................................",
                "......###..................###......",
                "......###..................###......",
                "......###..................###......",
                "....................................",
                ".............##......##.............",
                ".............##......##.............",
                ".............##......##.............",
                ".............##......##.............",
                "....................................",
                "......###..................###......",
                "......###..................###......",
                "......###..................###......",
                "....................................",
                "....................................",
                "....................................",
            },
            // Center
            new[]
            {
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....o..........................o....",
                "............#####..#####............",
                "............=..........=............",
                "............=..~~~~~~..=............",
                "....###........~~~~~~........###....",
                "....###........~~~~~~........###....",
                "............=..~~~~~~..=............",
                "............=..........=............",
                "............#####..#####............",
                "....o..........................o....",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
            },
            // Split
            new[]
            {
                "....................................",
                "...........##..........##...........",
                "...........##..........##...........",
                "...........##..........##...........",
                "...........##..........##...........",
                "...........##..........##...........",
                "....................................",
                "...o............................o...",
                ".....###........#..#........###.....",
                ".....###........#..#........###.....",
                "...o............................o...",
                "....................................",
                "...........##..........##...........",
                "...........##..........##...........",
                "...........##..........##...........",
                "...........##..........##...........",
                "...........##..........##...........",
                "....................................",
            },
            // Market
            new[]
            {
                "....................................",
                "....................................",
                "...o............................o...",
                "...====....###........###....====...",
                "...........###........###...........",
                "....................................",
                ".......~~~~..............~~~~.......",
                ".......~~~~....o....o....~~~~.......",
                "....................................",
                "..###..........................###..",
                "..###.....====........====.....###..",
                "....................................",
                ".......o....................o.......",
                "...====....###........###....====...",
                "...........###........###...........",
                "....................................",
                "....................................",
                "....................................",
            },
            // Scatter
            new[]
            {
                "....................................",
                "....................................",
                "....................................",
                "....o..o......##....##......o..o....",
                "..............##....##..............",
                "....##........................##....",
                "....##...~~~............~~~...##....",
                ".........~~~....o..o....~~~.........",
                "..o..............................o..",
                "..........===..........===..........",
                "....##........................##....",
                "....##.......o........o.......##....",
                "..............##....##..............",
                "...o..o.......##....##.......o..o...",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
            },
            // Boss
            new[]
            {
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
                "....................................",
            },
        };

        readonly GameObject root;
        readonly string[] layout;
        readonly SpriteRenderer door;
        readonly GameObject doorBlocker;
        readonly Sprite openDoor;
        readonly Sprite backdrop;
        readonly GameObject openGate;
        readonly float doorHalfWidth;
        readonly List<Sprite> crops = new List<Sprite>();
        readonly List<Obstacle> obstacles = new List<Obstacle>();
        readonly bool hasMire;

        public bool DoorIsOpen { get; private set; }
        public Vector2 ExitPoint => new Vector2(0f, HalfHeight + 0.5f);

        /// <summary>How far the camera can look.</summary>
        public Rect ViewArea => backdrop != null
            ? Rect.MinMaxRect(
                PixelToWorld(new Vector2(0f, backdrop.rect.height)).x, PixelToWorld(new Vector2(0f, backdrop.rect.height)).y,
                PixelToWorld(new Vector2(backdrop.rect.width, 0f)).x, PixelToWorld(new Vector2(backdrop.rect.width, 0f)).y)
            : Rect.MinMaxRect(-HalfWidth - TileViewMargin, -HalfHeight - TileViewMargin,
                HalfWidth + TileViewMargin, HalfHeight + TileViewTopMargin);

        /// <param name="backdrop">The region's painting, or null to build the room from tiles.</param>
        public Room(LevelRules region, int layoutIndex, bool boss, Sprite backdrop)
        {
            root = new GameObject("Room");
            layout = Layouts[layoutIndex];
            this.backdrop = backdrop;
            doorHalfWidth = backdrop != null ? PaintedDoorHalfWidth : TileDoorHalfWidth;
            string art = $"room/{region.id}_";
            hasMire = HasMire(region);

            BuildWallColliders();

            if (backdrop != null)
            {
                BuildBackdrop();
                BuildBlocks(Crop(CratePixels, new Vector2(0.5f, 0.5f), Mathf.Max(CratePixels.width, CratePixels.height)));
                openGate = BuildOpenGate();
            }
            else
            {
                BuildFloor(art, region);
                BuildWallTiles(art, region);
                BuildBlocks(Art.Get(art + "block"));

                var doorObject = new GameObject("Door");
                doorObject.transform.SetParent(root.transform);
                doorObject.transform.position = new Vector3(0f, HalfHeight + 0.5f, 0f);
                door = Greybox.AddSprite(doorObject, Art.Get(art + "door_closed"), Color.white, 2);
                openDoor = Art.Get(art + "door_open");
            }

            BuildObstacles(art, region);
            doorBlocker = AddCollider(new Vector2(0f, HalfHeight + 0.5f), new Vector2(doorHalfWidth * 2f, 1f));
            AddCollider(new Vector2(0f, HalfHeight + 1.5f), new Vector2(doorHalfWidth * 2f, 1f));
        }

        /// <summary>Adds something solid that reacts to dice. It goes when the room does.</summary>
        public RoomProp AddProp(Sprite sprite, Vector2 position)
        {
            var prop = new GameObject("Prop");
            prop.transform.SetParent(root.transform);
            prop.transform.position = position;
            Greybox.AddSprite(prop, sprite, Color.white, 6);
            prop.AddComponent<BoxCollider2D>().size = Vector2.one * PropSize;
            return prop.AddComponent<RoomProp>();
        }

        /// <summary>Adds something flat that the player walks over. It goes when the room does.</summary>
        public GameObject AddDecal(Sprite sprite, Vector2 position)
        {
            var decal = new GameObject("Decal");
            decal.transform.SetParent(root.transform);
            decal.transform.position = position;
            Greybox.AddSprite(decal, sprite, Color.white, 2);
            return decal;
        }

        public void OpenDoor()
        {
            if (door != null) door.sprite = openDoor;
            if (openGate != null) openGate.SetActive(true);
            DoorIsOpen = true;
            Object.Destroy(doorBlocker);
        }

        public bool IsAtExit(Vector2 position)
        {
            return position.y >= ExitY && Mathf.Abs(position.x) < doorHalfWidth;
        }

        /// <summary>True when an enemy can appear here without landing in a block.</summary>
        public bool IsOpen(Vector2 point)
        {
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    bool block = IsSolidMark(layout[row][column]);
                    if (block && Vector2.Distance(CellCenter(column, row), point) < SpawnClearance) return false;
                }
            }
            return true;
        }

        /// <summary>How fast anything can walk here: slow ground holds everyone back alike.</summary>
        public float SpeedAt(Vector2 point)
        {
            if (!hasMire) return 1f;

            int column = Mathf.FloorToInt(point.x + HalfWidth);
            int row = Mathf.FloorToInt(HalfHeight - point.y);
            if (column < 0 || column >= Columns || row < 0 || row >= Rows) return 1f;
            return layout[row][column] == MireMark ? MireSpeed : 1f;
        }

        /// <summary>Breaks or sets off whatever breakable things a blast reaches.</summary>
        public void BlastObstacles(Vector2 center, float radius, ArenaGame game)
        {
            foreach (Obstacle obstacle in obstacles.ToArray())
            {
                if (obstacle == null) continue;
                if (Vector2.Distance(obstacle.transform.position, center) <= radius + 0.5f) obstacle.Blasted(game);
            }
        }

        static bool IsSolidMark(char mark) => mark == BlockMark || mark == LowMark || mark == FeatureMark;

        /// <summary>Each land's feature does something different when dice reach it.</summary>
        static ObstacleKind FeatureOf(LevelRules region)
        {
            switch (region.id)
            {
                case "china":
                case "arabia":
                    return ObstacleKind.Explosive;
                case "vegas":
                    return ObstacleKind.Bumper;
                default:
                    return ObstacleKind.Breakable;
            }
        }

        static bool HasMire(LevelRules region) => region.id != "vegas" && region.id != "arabia";

        void BuildObstacles(string art, LevelRules region)
        {
            Sprite low = Art.Get(art + "low");
            Sprite feature = Art.Get(art + "feature");
            Sprite mire = hasMire ? Art.Get(art + "mire") : null;
            ObstacleKind featureKind = FeatureOf(region);

            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    char mark = layout[row][column];
                    Vector2 position = CellCenter(column, row);
                    if (mark == LowMark) AddObstacle(position, low, ObstacleKind.Low);
                    else if (mark == FeatureMark) AddObstacle(position, feature, featureKind);
                    else if (mark == MireMark && hasMire) AddTile(position, mire, MireOrder);
                }
            }
        }

        void AddObstacle(Vector2 position, Sprite sprite, ObstacleKind kind)
        {
            GameObject solid = AddCollider(position, Vector2.one);
            solid.name = kind.ToString();
            SpriteRenderer renderer = Greybox.AddSprite(solid, sprite, Color.white, ObstacleOrder);
            Obstacle obstacle = solid.AddComponent<Obstacle>();
            obstacle.Init(kind, renderer);
            obstacles.Add(obstacle);
        }

        public void Destroy()
        {
            Object.Destroy(root);
            foreach (var crop in crops) Object.Destroy(crop);
        }

        static Vector2 CellCenter(int column, int row)
        {
            return new Vector2(column - HalfWidth + 0.5f, HalfHeight - 0.5f - row);
        }

        void BuildBackdrop()
        {
            // Point filtering turns uneven when the painting is enlarged this much.
            backdrop.texture.filterMode = FilterMode.Bilinear;

            var image = new GameObject("Backdrop");
            image.transform.SetParent(root.transform);
            image.transform.position = PixelToWorld(backdrop.rect.size / 2f);
            image.transform.localScale = Vector3.one * (backdrop.pixelsPerUnit / BackdropPixelsPerUnit);
            Greybox.AddSprite(image, backdrop, Color.white, 0);

            // The crates painted into the corner stand on the floor, so they need to block.
            AddCollider(PixelToWorld(PaintedStackPixels.center), PaintedStackPixels.size / BackdropPixelsPerUnit);
        }

        /// <summary>The gate is part of the painting. Opening it folds its two leaves back over a lit doorway.</summary>
        GameObject BuildOpenGate()
        {
            var gate = new GameObject("Open Gate");
            gate.transform.SetParent(root.transform);

            var doorway = Rect.MinMaxRect(LeftGatePixels.xMin, LeftGatePixels.yMin, RightGatePixels.xMax, RightGatePixels.yMax);
            var light = new GameObject("Doorway");
            light.transform.SetParent(gate.transform);
            light.transform.position = PixelToWorld(doorway.center);
            light.transform.localScale = new Vector3(doorway.width / BackdropPixelsPerUnit, doorway.height / BackdropPixelsPerUnit, 1f);
            Greybox.AddSprite(light, Greybox.Square, GateLight, 1);

            AddGateLeaf(gate.transform, LeftGatePixels, 0f, LeftGatePixels.xMin);
            AddGateLeaf(gate.transform, RightGatePixels, 1f, RightGatePixels.xMax);

            gate.SetActive(false);
            return gate;
        }

        void AddGateLeaf(Transform parent, Rect pixels, float hingePivot, float hingePixelX)
        {
            var leaf = new GameObject("Gate Leaf");
            leaf.transform.SetParent(parent);
            leaf.transform.position = PixelToWorld(new Vector2(hingePixelX, pixels.center.y));
            leaf.transform.localScale = new Vector3(GateOpenWidth, 1f, 1f);
            Sprite sprite = Crop(pixels, new Vector2(hingePivot, 0.5f), BackdropPixelsPerUnit);
            Greybox.AddSprite(leaf, sprite, Color.white, 2);
        }

        /// <summary>Cuts a piece out of the painting, which needs no readable texture.</summary>
        Sprite Crop(Rect pixels, Vector2 pivot, float pixelsPerUnit)
        {
            var flipped = new Rect(pixels.x, backdrop.rect.height - pixels.yMax, pixels.width, pixels.height);
            Sprite crop = Sprite.Create(backdrop.texture, flipped, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            crops.Add(crop);
            return crop;
        }

        /// <summary>Converts a pixel in the painting, counted from its top left, to the world.</summary>
        static Vector2 PixelToWorld(Vector2 pixel)
        {
            return new Vector2(pixel.x - FloorCenterPixel.x, FloorCenterPixel.y - pixel.y) / BackdropPixelsPerUnit;
        }

        void BuildFloor(string art, LevelRules region)
        {
            Sprite[] floors = { Art.Get(art + "floor_0"), Art.Get(art + "floor_1") };
            Sprite decor = Art.Get(art + "decor");
            bool decorOnFloor = region.id == "japan" || IsGroundDecor(region);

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

        /// <summary>Some regions' decoration lies on the ground and would look wrong on a wall.</summary>
        static bool IsGroundDecor(LevelRules region) => region.id == "india" || region.id == "arabia" || region.id == "russia";

        void BuildWallTiles(string art, LevelRules region)
        {
            Sprite wall = Art.Get(art + "wall");
            Sprite decor = Art.Get(art + "decor");

            for (int column = -1; column <= Columns; column++)
            {
                float x = column - HalfWidth + 0.5f;
                bool doorway = Mathf.Abs(x) < doorHalfWidth;
                if (!doorway)
                {
                    AddTile(new Vector2(x, HalfHeight + 0.5f), wall, 1);
                    if (column % 4 == 1 && !IsGroundDecor(region)) AddTile(new Vector2(x, HalfHeight + 0.5f), decor, 2);
                }
                AddTile(new Vector2(x, -HalfHeight - 0.5f), wall, 1);
            }

            for (int row = 0; row < Rows; row++)
            {
                float y = HalfHeight - 0.5f - row;
                AddTile(new Vector2(-HalfWidth - 0.5f, y), wall, 1);
                AddTile(new Vector2(HalfWidth + 0.5f, y), wall, 1);
            }
        }

        void BuildWallColliders()
        {
            float topLength = HalfWidth - doorHalfWidth + 1f;
            float topX = doorHalfWidth + topLength / 2f;
            AddCollider(new Vector2(-topX, HalfHeight + 0.5f), new Vector2(topLength, 1f));
            AddCollider(new Vector2(topX, HalfHeight + 0.5f), new Vector2(topLength, 1f));
            AddCollider(new Vector2(0f, -HalfHeight - 0.5f), new Vector2(HalfWidth * 2f + 2f, 1f));
            AddCollider(new Vector2(-HalfWidth - 0.5f, 0f), new Vector2(1f, HalfHeight * 2f + 2f));
            AddCollider(new Vector2(HalfWidth + 0.5f, 0f), new Vector2(1f, HalfHeight * 2f + 2f));
        }

        void BuildBlocks(Sprite block)
        {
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
