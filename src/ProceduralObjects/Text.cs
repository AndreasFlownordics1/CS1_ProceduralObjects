namespace CS1ProceduralObjects
{
    /// <summary>Every word the player sees, in one place so it can be translated later.</summary>
    public static class Text
    {
        public const string Name = "CS1_ProceduralObjects";
        public const string Title = "Procedural Objects";
        public const string Description = "Reshape, resize and paint any building or prop, and put your own pictures and signs on it. Also shows what the old Procedural Objects left in your cities.";

        // Buttons
        public const string Close = "Close";
        public const string Cancel = "Cancel";
        public const string LookAgain = "Look again";
        public const string Workshop = "Workshop";
        public const string Folder = "Folder";
        public const string Search = "Search";

        // The panel
        public const string DragHelp = "Drag here to move the panel.";
        public const string CloseHelp = "Closes the panel. Everything stays as it is in the city.";
        public const string UndoHelp = "Takes this back: {0}.", RedoHelp = "Does this again: {0}.";
        public const string NothingToUndo = "There is nothing to take back.", NothingToRedo = "There is nothing to do again.";
        public const string CopyHelp = "Makes another one right beside it.";
        public const string DeleteHelp = "Takes it out of the city. Undo brings it back.";
        public const string DeleteAsk = "Take {0} out of the city?\n\nUndo brings everything back.", DeleteYes = "Delete";
        public const string CardHelp = "Click to see what you have chosen, and to choose more or less.", CardBackHelp = "Click to go back to the tool you used.";
        public const string TypeHelp = "Click to type a number.", TypeLengthHelp = "Click to type a number. It can have a unit of its own, such as 3 ft or 50 cm.", TypeAngleHelp = "Click to type a number. It can have a unit of its own, such as 90\u00B0 or 1.5 rad.";
        public const string ResetHelp = "Puts it back to the usual.";
        public const string SearchFieldHelp = "Type a part of the name.";
        public const string ClearSearch = "Shows all of them again.";

        public static readonly string[] Tools = { "Move", "Turn", "Size", "Picture", "Color", "Text", "More" };
        public static readonly string[] ToolHelp =
        {
            "Move it, in the city or in small steps.", "Turn it, or let it lean.", "Make it longer, wider or taller.", "Put another picture on it.", "Give it another color.",
            "Write on it, or paint fields in a color.", "When it is seen, its shadow, layers and groups, and how it moves."
        };

        // What the mouse and the keys do
        public const string KeyCtrl = "Ctrl", CtrlOther = "choose more", CtrlChosen = "leave a copy", CtrlHouse = "drag a free copy away";
        public const string KeyShift = "Shift", ShiftDoes = "in steps", KeyAlt = "Alt", AltThing = "up and down", AltHandle = "slowly", KeyRight = "Right button", RightDoes = "turn";
        public const string KeyMakeDoes = "make one of what is in your hand", KeyPasteDoes = "put a copy here", KeyDoesSame = "does the same";
        public const string Picked = "Copied. Point at a place and press {0} to put it there. On the page More it can take the place of others.", PickedNoKey = "Copied. On the page More it can take the place of others.";
        public const string NothingPicked = "Nothing has been copied. Choose something, and press {0}.", NothingPickedNoKey = "Nothing has been copied.";
        /// <summary>In the order of <see cref="FollowNames"/>.</summary>
        public static readonly string[] FollowsNow = { "What you drag follows the ground now.", "What you drag lands on whatever is below it now.", "What you drag keeps its height now." };

        // What the mouse points at in the city
        public const string StepFree = "Make it free";
        public const string ClickIt = "{0}. Click to choose it, or drag it at once.", ClickFlat = "{0}. Click to choose it. A drag that begins here draws a frame.", ClickGroup = "{0}, in a group. Click to choose the group, or click twice for only this one.";
        public const string DragIt = "Drag to move it, or hold the right button and drag to turn it. Alt and a click take what lies behind.";
        public const string ClickBuilding = "{0}, a building in the city. Click to get a free one that looks the same.";
        public const string Dragging = "Let go to keep it like this, or press Esc to put it back.";
        public const string FrameHelp = "Let go to choose everything in the frame.";
        public const string PullArrow = "Drag to move it in this direction only.", PullRing = "Drag to turn it this way.", PullSide = "Drag to move this side. The other side stays where it is.";

        // Behind the card
        public const string ChosenHelp = "Click a kind to keep only that. Alt and a click in the city take what lies behind.";
        public const string ChosenNow = "Chosen now", KeepHelp = "Click to keep only these, and let go of the others.", LetGoHelp = "Lets go of these.";
        public const string From = "From", FromHelp = "Where the asset comes from. Click to open its page in the Workshop.", FromWorkshop = "Workshop", FromHere = "This mod", FromTheGame = "The game";
        public const string ChooseLike = "Choose all in the city with the same";
        /// <summary>In the order of <see cref="Same"/>.</summary>
        public static readonly string[] Likes = { "Kind", "Picture", "Color", "Layer" };
        public static readonly string[] LikesHelp = { "Chooses all {0} of the same kind.", "Chooses all {0} with the same picture.", "Chooses all {0} with the same color.", "Chooses all {0} in the same layer." };
        public const string NoOthers = "There are no others in the city.";

        // What the mouse can choose
        public const string CanBeClicked = "What can be clicked", CanBeClickedHelp = "Leave something out when it is in the way of what you want to click.";
        public const string Everything = "Everything", NotThese = "Not {0}";
        public const string OfTheGame = "Of the game", PropsOfGame = "props of the game", BuildingsOfGame = "buildings of the game";
        /// <summary>In the order of <see cref="Sort"/>.</summary>
        public static readonly string[] Sorts = { "Props", "Buildings", "Decals", "Surfaces", "Walls and boxes" };
        public const string TakeHelp = "Click to leave these out, or to take them in again. It also counts for a frame.";
        public const string PropsElsewhere = "Another mod keeps the props of this city in a list of its own, so they cannot be chosen here. Extended Managers Library does that, and Prop Anarchy needs it.";
        public const string Groups = "Groups";
        public static readonly string[] GroupWays = { "Whole", "One by one" };
        public static readonly string[] GroupWaysHelp = { "A click chooses everything in the group. A second click chooses only the one you point at.", "A click chooses only the one you point at, also when it is in a group." };

        // When nothing is chosen
        public const string StartHelp = "Click something in the city to change it: an object, or any prop or building of the game.";
        public const string MakeNew = "Make something new";
        public static readonly string[] Kinds = { "Wall", "Floor", "Box", "Sign" };
        public static readonly string[] KindHelp =
        {
            "A wall to pull to the length you need. Bricks and other pictures repeat along it.", "A thin floor or roof. The picture repeats, so tiles keep their size.",
            "A box to pull into any shape.", "A thin sign to write on. It can also show your own picture."
        };
        public const string InThisCity = "In this city";
        public const string Objects = "Objects", ObjectsHelp = "All objects in this city, also those that cannot be shown. Click for more numbers.";
        public const string SortHelp = "Click to choose all of them.", NoneSeen = "None of them can be seen now.";
        public const string GroupsHelp = "Things that are chosen together.";
        public const string Reshaped = "With their own shape", ReshapedHelp = "All their corners are saved with the city, so they take more room there than others do.";
        public const string PicturesShown = "Pictures", PicturesShownHelp = "Pictures on objects, and how much room they take in the memory of the graphics card.", InMemory = "{0}, {1} MB";
        public const string Pieces = "Drawn in pieces", PiecesHelp = "Things that look the same are joined, because the game is quicker with a few large pieces than with many small ones.";
        // Measuring
        public const string Measure = "Measure", MeasureHelp = "How far it is between two places in the city, how much higher one is, and the angle between lines.";
        public const string Measuring = "Measure", MeasuringHelp = "Click two places in the city. The mouse is drawn to the corners of things.";
        public const string NotMeasured = "\u2013";
        public const string Distance = "Distance", DistanceHelp = "Straight from one place to the other.";
        public const string OnMap = "On the map", OnMapHelp = "The same as if both places were equally high.";
        public const string HigherUp = "Up", HigherUpHelp = "How much higher the second place is.";
        public const string Steep = "Slope", SteepHelp = "How steep the line is.";
        public const string AngleBetween = "Angle", AngleBetweenHelp = "Between the last two lines. Hold Ctrl and click a third place to get one.";
        public const string AllLines = "All lines", AllLinesHelp = "All lines together, when you have gone on with Ctrl.";
        public const string Clear = "Clear", ClearHelp = "Takes all lines away.", Done = "Done", DoneHelp = "Stops measuring. Escape does the same.";
        public const string CtrlMeasure = "go on", AltMeasure = "no corners", RightMeasure = "back";
        public const string BetweenThem = "Between them", BetweenThemHelp = "From the middle of one to the middle of the other.";
        public const string CannotBeShown = "Cannot be shown", CannotBeShownHelp = "Something they are made from is not on this computer. Click to see what, and where to get it.";
        public const string LacksPicture = "Without their picture", LacksPictureHelp = "Their picture or font is not on this computer. Click to see which.";
        public const string HideLayer = "Hides everything in this layer.", ShowLayer = "Shows everything in this layer.";
        public const string Layers = "Layers", LayerRowHelp = "Click for what you can do with this layer.", LayerIsEmpty = "There is nothing in this layer.";
        public const string ChooseLayer = "Choose all", ChooseLayerHelp = "Chooses everything in this layer.", Rename = "Rename", RenameHelp = "Gives the layer another name.";
        public const string MoveUp = "Up", MoveUpHelp = "Moves the layer up in this list.", MoveDown = "Down", MoveDownHelp = "Moves the layer down in this list.";
        public const string Remove = "Remove", RemoveLayerHelp = "Takes the layer away. What is in it stays in the city.";

        // A building of the game is chosen
        public const string BuildingHelp = "Nothing happens to the building before you ask for it.";
        public const string BuildingAbout = "This building is a part of the city, so it cannot be changed where it stands. A free one looks the same and can be changed in every way, but nobody lives or works in it. The trees, lamps and fences around it do not come along.";
        public const string FreeCopy = "Make a free copy beside it", FreeCopyHelp = "The building stays as it is, and you get a free one right beside it.";
        public const string MakeFree = "Make this one free", MakeFreeHelp = "Takes the building and everyone in it out of the city, and puts a free one in its place. Undo builds a new one there, and people have to move in again.";
        public const string WithParts = "With its smaller buildings", WithPartsHelp = "A free copy also gets the smaller buildings that belong to this one. Together they are a group.";
        public const string MustStay = "This one has to stay, because roads, pipes or an area of the city hang on to it.";
        public const string BuildingAlone = "A building of the city can only be chosen alone.";
        public const string BuildingStays = "A building of the city stays where it is. Hold Ctrl to drag a free copy away.";
        public const string CannotUse = "{0} cannot be used, because the game keeps its shape to itself.";
        public const string NoLight = "This one gives light or smoke. A free one does not, so it stops when you change it.";
        public const string NoRoom = "The game has no room for more, so something could not come back to the city. The game's log says what.";

        // Move
        public const string MoveHelp = "Drag it along the ground in the city, or pull an arrow.";
        public static readonly string[] Directions = { "Along itself", "Along the map" };
        public static readonly string[] DirectionsHelp = { "The arrows and sliders follow the way it is turned.", "The arrows and sliders follow the map: east, north and up." };
        public const string Sideways = "Sideways", Forward = "Forward", Up = "Up", East = "East", North = "North";
        public const string ShiftHelp = "How far it has been moved since you chose it.";
        public const string AboveGround = "Above the ground", AboveGroundHelp = "From the ground to its lowest point. 0 stands on the ground.";
        public const string AboveWater = "Above the water", AboveWaterHelp = "How high it is over the water, or over the ground where there is none. At 0 it floats.";
        public const string OnWater = "Put on the water", OnWaterHelp = "Puts each of them down on the water, or on the ground where there is none.";
        public const string OnGround = "Put on the ground", OnGroundHelp = "Puts each of them down on the ground where it stands.";
        public const string BackMove = "Puts it back where it was when you chose it.";
        public const string Follows = "Follows";
        public static readonly string[] FollowNames = { "Ground", "Anything", "Nothing" };
        public static readonly string[] FollowHelp = { "What stands on the ground stays on it while you drag it around.", "It lands on whatever you drag it over: a roof, a road, a prop or another object.", "It keeps its height while you drag it around." };
        /// <summary>The first and the last are the same for all things.</summary>
        public static readonly string[] FollowHelpDecal = { FollowHelp[0], "It lands on roads and surfaces too. The game does not paint decals on buildings and props.", FollowHelp[2] };
        public const string OnceMore = "Once more", OnceMoreHelp = "Moves or turns it the same way as last time. It leaves a copy behind when that did.";
        public const string InRow = "Many in a row", InRowHelp = "Makes copies in a row or a circle. Change the numbers until it looks right.";
        public const string OneCopy = "1 copy", ManyCopies = "{0} copies", Copies = "Copies", CopiesHelp = "How many there are besides this one.";
        public static readonly string[] RowWays = { "Sideways", "Forward", "Up" };
        public static readonly string[] RowWaysHelp = { "The row goes to the side.", "The row goes forward.", "They stand on top of each other." };
        public const string Apart = "Distance", ApartHelp = "From the middle of one to the middle of the next. Below 0 the row goes the other way.", BackApart = "Puts them side by side.";
        public const string EachTurn = "Turn each", EachTurnHelp = "Each one is turned this much more than the one before, so the row bends.", BackEachTurn = "Makes the row straight.";
        public const string EachUp = "Lift each", EachUpHelp = "Each one stands this much higher than the one before, as on a stair. At 0 they follow the ground.", BackEachUp = "Lets them follow the ground.";
        public const string Circle = "Close the circle", CircleHelp = "Turns each of them so much that the last one stands beside the first.";
        public const string ChooseRow = "Choose them all", ChooseRowHelp = "Chooses the whole row, to move it or to make a group of it.";
        public const string Differ = "Make them differ", DifferHelp = "Lets each of them stand a little differently, as trees and stones do.";
        public const string DifferTurn = "Turned by up to", DifferTurnHelp = "Turns each of them around by chance, to either side.";
        public const string DifferLean = "Leaning by up to", DifferLeanHelp = "Tips each of them by chance, to any side.";
        public const string DifferSize = "Size by up to", DifferSizeHelp = "Makes each of them larger or smaller by chance.";
        public const string BackDiffer = "Makes them as they were.", Shuffle = "Shuffle", ShuffleHelp = "Does it again with other luck.";

        // Turn
        public const string TurnHelp = "Pull a ring in the city to turn it that way.";
        public const string Around = "Around", AroundHelp = "Turns it around on the spot.";
        public const string LeanForward = "Lean forward", LeanForwardHelp = "Tips it forward or backward.";
        public const string LeanSideways = "Lean sideways", LeanSidewaysHelp = "Tips it to one side or the other.";
        public const string StandUp = "Stand upright", StandUpHelp = "Takes the lean away. It keeps facing the same way.";
        public const string QuarterHelp = "Turns it around by this much.";
        public const string BackTurn = "Turns it back to how it was when you chose it.";

        // Size
        public const string SizeHelp = "Pull a square in the city to move that side.";

        // Corners, edges and sides
        public static readonly string[] Grasps = { "Whole thing", "Corners", "Cage" };
        public static readonly string[] GraspsHelp = { "Makes it larger or smaller by its sides.", "Lets you pull its own corners, edges and sides, and give it any shape.", "Puts a cage around it. Everything in the cage follows when you pull the cage." };
        public const string CornersHelp = "Pull a corner, an edge or a side. Corners and edges go along one direction, or freely with Ctrl. Click to choose one, or drag a frame around several.", CageHelp = "Pull a corner, an edge or a side of the cage. Everything in it follows.";
        public static readonly string[] PullHolds = { "Drag to pull this corner along one direction. Hold Ctrl to pull it freely. It sticks to other corners.", "Drag to pull this edge along one direction. Hold Ctrl to pull it freely. It sticks to other corners.", "Drag to pull this side out or push it in." };
        public const string PullFlat = "Drag to pull it along one direction on the ground. Hold Ctrl to pull it freely.", DragCorners = "Drag to move what is chosen along the ground.", FrameCorners = "Let go to choose all corners in the frame.";
        public const string AltCorner = "in and out", AltWall = "sideways", CtrlFreely = "freely", DragCornerFrame = "choose a frame";
        public const string ChooseCorners = "Click a corner, an edge or a side in the city first.";
        public const string NoneChosen = "Nothing chosen", OneSide = "A side", OneEdge = "An edge", OneCorner = "A corner", ManyCorners = "{0} corners", AllCorners = "All corners";
        public const string EveryCorner = "All", EveryCornerHelp = "Chooses every corner.", OtherCorners = "The others", OtherCornersHelp = "Chooses all corners that are not chosen now, and lets go of these.", NoCorners = "None", NoCornersHelp = "Lets go of all corners.";
        public static readonly string[] CornerToolsHelp = { "Arrows in the city move what is chosen.", "Rings in the city turn what is chosen around its middle.", "Squares in the city make what is chosen larger or smaller." };
        public const string CornerShiftHelp = "How far they have been moved since you chose them.", BackCorners = "Puts them back where they were when you chose them.", CornersAboveHelp = "From the ground to the lowest of the chosen corners.";
        public const string CornerTurnHelp = "How far they have been turned since you chose them.", BackCornerTurn = "Turns them back.", CornerSizeHelp = "From one end of what is chosen to the other.";
        public const string CageRoom = "Room in the cage", CageRoomHelp = "How much larger the cage is than what is in it.", BackCageRoom = "Lets the cage fit closely again.", NewCage = "New cage", NewCageHelp = "Puts a straight cage around everything as it is now.";
        public const string TidyUp = "Tidy up", TidyUpHelp = "Merge corners, line them up, or put them on the ground.";
        public static readonly string[] Tidies = { "Merge", "Line up", "Flatten" };
        public static readonly string[] TidiesHelp = { "Moves the chosen corners to one place. From then on they are one corner.", "Puts the chosen corners on a straight line between the two that are farthest apart.", "Puts the chosen corners at the same height." };
        public const string Loosen = "Loosen", LoosenHelp = "Lets the chosen side come away from the others. When only corners are chosen, all sides come apart there.", Loosened = "Now you can pull it away from the others.", CannotLoosen = "The asset was made with the same points for the sides here, so they cannot be pulled apart.";
        public const string TakeSide = "Take the side away", TakeSideHelp = "Makes a hole where the chosen side is.", NoSide = "Click a side in the city first.", SideIsShared = "The asset was made with the same points for this side and the ones beside it, so it cannot be taken away.";
        public const string CornersOnGround = "Put the corners on the ground";
        public static readonly string[] Landings = { "Together", "One by one", "Follow it" };
        public static readonly string[] LandingsHelp = { "Moves them all equally far, until the lowest one is on the ground.", "Puts every corner down on the ground where it is.", "Keeps every corner as high above the ground as it was above the lowest one, so it bends the way the ground does." };
        public const string OnRoofs = "Also on roads and roofs", OnRoofsHelp = "Roads, buildings and other things count as the ground.";
        public const string Lay = "Lay it on something", LayHelp = "Shapes it after the ground, a roof or a wall. Every corner goes the same way until something stops it.";
        public static readonly string[] Lays = { "Nothing", "Below", "Above", "Behind" };
        public static readonly string[] LaysHelp = { "Leaves it as it was.", "Lets every corner go down, to the ground, a road or a roof.", "Lets every corner go up, to what is above it.", "Lets every corner go away from you, to a wall or a hill." };
        /// <summary>When there is nothing on that side.</summary>
        public static readonly string[] LayNothing = { "", "There is nothing below it.", "There is nothing above it.", "There is nothing behind it. Turn the view, so that you look at the wall." };
        public const string LayMuch = "How much", LayMuchHelp = "At 100 % it touches everywhere. With less, it is somewhere between that and how it was.", BackLayMuch = "Lets it touch everywhere.";
        public const string LayGap = "Gap", LayGapHelp = "How far it stays away from what it lies on.", BackLayGap = "Puts the gap back to what it was.";
        public const string DrawOutline = "Draw its outline", DrawOutlineHelp = "Click its corners in the city, one after the other. It takes the shape at once.", MostOutline = "up to {0} corners";
        public const string Outline = "Its outline", OutlineCorners = "Corners", OutlineOf = "{0} of {1}", OutlineArea = "Area";
        public const string OutlineHelp = "Click where the next corner goes. The first corner once more finishes it.";
        public const string FinishOutline = "Done", FinishOutlineHelp = "Keeps the corners that are there. Enter does the same.", CancelOutline = "Put it back", CancelOutlineHelp = "It gets the shape it had before. Escape does the same.";
        public const string OutlineCrosses = "The lines cross each other.", OutlineSpills = "It cannot be bent around that corner, so some of it lies outside the lines. Use two beside each other.", OutlineTooWide = "It cannot be more than {0} wide.";
        public const string KeyEnter = "Enter", EnterDone = "done", RightBack = "one back";
        public const string LayThick = "Thickness", LayThickHelp = "How much of its own thickness is left. At 0 % it is as flat as paint.", BackLayThick = "Gives it its own thickness.";
        public const string GroundThrough = "Between its corners the ground comes through by up to {0}. Make the gap larger, or use an asset with more than {1} corners.";
        public const string WallThrough = "Between its corners, what it lies on comes through by up to {0}. Make the gap larger, or use an asset with more than {1} corners.";
        public const string Recenter = "Put its own place back in the middle", RecenterHelp = "Move It and other mods turn a thing around its own place, and that is left behind when a side is pulled far away. Nothing can be seen to move.", IsCentered = "Its own place is where it should be already.";
        public const string TooFewCorners = "Choose at least two corners first.", TooFewToLine = "Choose at least three corners first.";
        public const string KeepShape = "Keep the shape", KeepShapeHelp = "Width, height and depth follow each other.";
        public const string WidthName = "Width", HeightName = "Height", DepthName = "Depth", SizeRowHelp = "Measured along its own directions.";
        public const string Scale = "Size", ScaleHelp = "All of them together, in percent of what they were when you chose them.";
        /// <summary>Only for decals.</summary>
        public const string PaintHeight = "Paint height", PaintHeightHelp = "How far up and down it paints. Make it larger on a steep slope.";
        public const string PaintSides = "The picture";
        public static readonly string[] PaintNames = { "Gets larger", "Is cut" };
        public static readonly string[] PaintHelp = { "The picture follows the size.", "The picture keeps its size, and the sides show more or less of it." };
        public const string OwnSize = "The asset's own shape", OwnSizeHelp = "Gives it back the size and shape it was made with.";
        public const string Mirror = "Mirror", MirrorHelp = "Swaps left and right.";
        public const string BackSize = "Gives it the size it had when you chose it.", BackScale = "Gives them the size they had when you chose them.";
        public const string ShapeIsLocked = "The game keeps the shape of this asset to itself, so its size cannot be changed. Everything else can.";

        // Picture
        public const string PictureHelp = "Click a picture to put it on. PNG files in your own folder are shown here too.";
        public const string OnlyThis = "Only this one", OnlyThese = "Only these", Everywhere = "All {0} with this picture";
        public static readonly string[] Picturings = { "The same on all", "One each, in order" };
        public static readonly string[] PicturingsHelp = { "Everything that is chosen gets the picture you click.", "The first from the left gets the picture you click, and the next ones get the pictures that follow it." };
        public const string OnlyThisHelp = "The picture is put on what you have chosen.", EverywhereHelp = "The picture is put on every object in the city that has the same picture now.";
        public const string SearchPictures = "Search {0} pictures";
        public static readonly string[] Sources = { "All", "Mine", "Workshop", "In this city" };
        public static readonly string[] SourcesHelp = { "Every picture on this computer.", "The pictures in your own folder.", "Pictures from Workshop packs you subscribe to.", "Pictures that something in this city has now." };
        public const string OwnPictureTile = "Own", OwnPictureHelp = "The picture that belongs to the asset.";
        public const string PictureAbout = "{0}, from {1}. {2} x {3} pixels.", MyPictureAbout = "{0}, one of your own. {1} x {2} pixels.";
        public const string PictureIsGone = "Its picture {0} is not on this computer. Choose another one, or put it in your folder.";
        public const string NoneHere = "There are none here yet.";
        public const string NoPictures = "No picture has that name.", LookingForPictures = "Looking for pictures...";
        public const string RepeatEvery = "Repeat every", RepeatHelp = "How many meters the picture covers before it starts again.";
        public const string Once = "Once on each side", OnceHelp = "Stretches the picture over the whole side, as on a sign.";
        public const string MyFolder = "Open my folder", MyFolderHelp = "Opens the folder for your own pictures. Put PNG files in it, and click Look again.";
        public const string LookForPicturesHelp = "Reads the folders again, when you have added a picture.";

        // Color
        public const string ColorHelp = "The color is mixed with the picture. White leaves the picture as it is.";
        public const string AssetColor = "As the asset", AssetColorHelp = "Takes the color away again.";
        public const string Hue = "Hue", Much = "Saturation", Bright = "Brightness", ColorSliderHelp = "Drag, or turn the wheel for small steps.";
        public const string HexHelp = "The color as six letters and digits, such as D9B77C.";
        public const string Recent = "Used before", RecentHelp = "Gives it this color.";
        public static readonly string[] Colorings = { "One color", "From one to another" };
        public static readonly string[] ColoringsHelp = { "Everything that is chosen gets the same color.", "The color turns into another from one end to the other. The two dots in the city show where." };
        public static readonly string[] EndHelps = { "The color it begins with. Click, and choose it below.", "The color it ends with. Click, and choose it below." };
        public const string SwapEnds = "Swap", SwapEndsHelp = "Lets the two colors change places.";
        public const string PullEnd = "The color begins or ends here. Drag it to another of the things you have chosen.", KeyDrag = "Drag", DragEnd = "to another thing";
        public const string OwnColors = "Colors of the asset", OwnColorsHelp = "It was made in these colors. Click one to use it.";
        public const string MixColors = "Mix them", MixColorsHelp = "Gives each of them one of its asset's colors by chance, as the game does.";

        // Text
        public const string TextHelp = "Click a text to write in it, and drag it to its place. It works here on the picture, and on the thing itself in the city.";
        public const string CannotWrite = "The game lays a surface over the ground, so nothing can be written on it. Put a thin box on it, and write on that.";
        /// <summary>What a new text says until the player has written something.</summary>
        public const string FirstText = "Text";
        public const string NewText = "New text", NewTextHelp = "Puts a text on the picture and lets you write it. A double click on the picture does the same.";
        public const string NewField = "New colored field", NewFieldHelp = "Puts a colored field on the picture, such as the ground of a sign. Texts lie on top of it.";
        public const string WordsHelp = "What it says. The text on the thing changes while you write.";
        public const string TurnText = "Turns it a quarter to the right.", CopyText = "Makes a second one below it.", DeleteText = "Takes it away.";
        public const string WholePicture = "Shows all of the picture again.";
        public const string ClickText = "Click to write in it, and drag to move it.", ClickField = "Click to change it, and drag to move it.", PullText = "Drag to make it larger or smaller.", ClickBehind = "Click to change the colored field behind the rest.";
        public const string ShiftStraight = "straight", AltFreely = "to any place";
        public const string PictureRepeats = "The text repeats with the picture.", ShowOnce = "Show it once", ShowOnceHelp = "Shows the whole picture once on each side, so that the text is there only once.";
        public static readonly string[] Writings = { "Only this one", "On all of them" };
        public static readonly string[] WritingsHelp = { "Only the text on the last one you chose is changed.", "The text with the same place in the list is changed on everything you have chosen." };
        public const string SameText = "Write the same on all", SameTextHelp = "Puts everything that is written on this one on all others you have chosen, too.";
        public const string PasteText = "Paste", PasteTextHelp = "Puts the text you have copied on this one.";
        public static readonly string[] Styles = { "Normal", "Bold", "Italic" };
        public static readonly string[] StylesHelp = { "The font as it is.", "The bold letters of the font.", "The leaning letters of the font." };
        public const string TextSize = "Size", TextSizeHelp = "From one line of the text to the next. A capital letter is about two thirds of it.";
        public const string FontName = "Font", FontHelp = "The font it is written in.", SearchFonts = "Search in {0} fonts", NoFonts = "No fonts found", FontIsGone = "{0} (not here)";
        public const string FontRowHelp = "Writes it in this font.";
        public const string FitLetters = "Fit the letters together", FitLettersHelp = "Works out how close each two letters can stand, such as an A and a V, and writes it in the file of this font.";
        public const string FitAsk = "The file of this font already says how close its letters stand, in {0} lines.\n\nDo you want to work it out again? The lines that are there now are replaced.", FitYes = "Work it out";
        public const string LettersFit = "{0} pairs of letters stand closer now. It says so at the end of the font's file.";
        public const string Ink = "Color", InkHelp = "Click to mix another color.", QuickInkHelp = "Gives it this color.";
        public static readonly string[] FieldParts = { "Field", "Border" };
        public static readonly string[] FieldPartsHelp = { "The color below is the one of the field.", "The color below is the one of its border." };
        public const string SeeThrough = "See-through", SeeThroughHelp = "How much of the picture can be seen through it.";
        public const string Border = "Border", BorderHelp = "How thick the line around it is.";
        public const string FieldWidth = "Width", FieldHeight = "Height", FieldSizeHelp = "Its size on the thing. You can also drag its sides.";
        public const string TextPlace = "Place and shape", TextPlaceHelp = "Numbers for where it is, how wide its letters are, and how far they stand from each other.", FieldPlace = "Exact place", FieldPlaceHelp = "Numbers for where it is on the picture.";
        public const string FromLeft = "From the left", FromTop = "From the top", FromSideHelp = "How far it is from the edge of the picture.";
        public const string CenterAcross = "Center", CenterUp = "Center up and down", CenterHelp = "Puts it in the middle of the picture.";
        public const string LetterWidth = "Width of letters", LetterWidthHelp = "100 % is how the font was drawn.";
        public const string LetterGap = "Room between letters", LetterGapHelp = "How far the letters stand from each other.";
        public const string AllTexts = "Texts and fields", AllTextsHelp = "Everything on the picture. The first one lies on top of the others.", TextRowHelp = "Click to choose it.";
        public const string FieldRow = "Colored field", EmptyRow = "(empty)";
        public const string RaiseText = "Puts it on top of the one above it in the list.", LowerText = "Puts it below the next one in the list.";
        public const string Signs = "Special letters", SignsHelp = "Signs that are not on the keyboard, such as an arrow or a plane.", SignHelp = "Click to put it in the text.";
        public static readonly string[] SignKinds = { "Pictures", "Arrows", "Numbers", "Letters" };
        public static readonly string[] SignKindsHelp = { "Planes, buses, stars and other small pictures.", "Arrows in all directions.", "Numbers in circles, and very small ones.", "Letters with accents, and letters of other languages." };
        public const string FieldGone = "The colored field that hid the whole picture is gone. Undo brings it back.";
        public const string NothingWritten = "There is no text on it yet.";
        public const string PickedText = "Copied. Choose something and press {0} to put the text on it.", PickedTextNoKey = "Copied. Choose something, and press Paste to put the text on it.";

        // More
        public const string MoreHelp = "Point at a line to see what it does.";
        public const string SeenWhen = "Seen", SeenFrom = "From how far away", SeenFromHelp = "The farther away it can be seen, the more the game has to draw.";
        public static readonly string[] Times = { "Always", "At night", "By day" };
        public static readonly string[] TimesHelp = { "It is always there.", "It only shows up when it gets dark, such as a lit window.", "It goes away when it gets dark." };
        public const string BySize = "By its size", BySizeHelp = "A large object is seen from farther away than a small one.";
        public const string FromEverywhere = "From everywhere", FromEverywhereHelp = "It is never hidden. Good for a few large things, not for many.";
        public const string Unlimited = "Everywhere";
        public const string Shadow = "Casts a shadow", ShadowHelp = "Thin things on the ground look better without one.";
        public const string Glow = "Lights are on", GlowHelp = "Its signs and lamps shine as they do in the game. In the old mod they are always dark.";
        public const string Edges = "Edges";
        public static readonly string[] EdgeNames = { "As made", "Soft", "Sharp" };
        public static readonly string[] EdgesHelp = { "The light falls as the maker of the asset wanted it.", "Edges look round.", "Edges look sharp. Good for walls and boxes." };
        public const string OnSlopes = "Goes up and down with the ground", OnSlopesHelp = "It has the shape of the hill it stands on, as in the game. Turn it off to keep it straight.";
        public const string OnWaves = "Moves with the waves", OnWavesHelp = "It goes up and down on the water, as in the game. Turn it off when other things stand on it.";
        public const string Foundation = "Foundation reaches the ground", FoundationHelp = "On a slope it goes down as far as it has to, so there is no gap below the house.";
        public const string OnlyGround = "Only on the ground", OnlyGroundHelp = "What stands on it is not painted. Turn it off on a slope, where a part of it would be missing.";
        public const string InsideOut = "Inside out", InsideOutHelp = "Shows the inside and hides the outside, for a room you look into.";
        public const string Layer = "Layer", LayerHelp = "A layer has a name, and can be hidden with one click.", NoLayer = "None", NewLayer = "New layer", NewLayerHelp = "Makes a layer and puts this in it.", LayerName = "Layer {0}", Mixed = "Different";
        public const string Group = "Group", GroupHelp = "What is in a group is chosen and moved together.", NoGroup = "None";
        public const string MakeGroup = "Make a group", MakeGroupHelp = "From now on they are chosen and moved together.", TakeApart = "Take apart", TakeApartHelp = "Each of them can be chosen by itself again.";
        public const string TakeOut = "Take it out", TakeOutHelp = "Takes this one out of its group. The others stay together.";
        public const string Lead = "Let the others follow it", LeadHelp = "The way this one faces is the way of the whole group from now on.";
        public const string Moving = "Movement", MovingHelp = "Lets it move by itself, such as an elevator, a gate or a mill.";
        public static readonly string[] Movings = { "Stands still", "Back and forth", "Turns" };
        public static readonly string[] MovingsHelp = { "It stays where it is. How it moved is remembered.", "It goes to another place and back again, such as an elevator. Drag the arrows in the city to that place.", "It turns around a line, such as a mill or a gate. Drag the arrows in the city to that line." };
        public const string SomeMove = "Some of them", MovesWithGroup = "With its group";
        public const string GoesHelp = "How far it goes in this direction.";
        public const string TimeEach = "Time each way", TimeEachHelp = "How long it takes from one end to the other.", RestEach = "Rest at each end", RestEachHelp = "How long it waits before it goes on.";
        public const string TimeThere = "Time there", TimeThereHelp = "How long it takes from here to the other end.", RestThere = "Rest there", RestThereHelp = "How long it waits at the other end.";
        public const string TimeBack = "Time back", TimeBackHelp = "How long it takes back to where it began.", RestHere = "Rest here", RestHereHelp = "How long it waits where it began.";
        public const string TwoTimes = "Another time on the way back", TwoTimesHelp = "Lets you choose a time for each way, and a rest for each end.";
        public const string Speed = "Speed";
        public static readonly string[] Speeds = { "Even", "Soft" };
        public static readonly string[] SpeedsHelp = { "It is as fast all the way.", "It begins slowly, and slows down before it stops." };
        public const string TurnsLike = "Turns like";
        /// <summary>Around an upright line, a line from side to side, and one from front to back.</summary>
        public static readonly string[] TurnLikes = { "A door", "A bridge", "A mill" };
        public static readonly string[] TurnLikesHelp = { "Around an upright line, such as a door or a carousel.", "Around a line from side to side, such as a drawbridge or a swing.", "Around a line from front to back, such as the sails of a mill you look at." };
        public const string TurnsFar = "How far", TurnsFarHelp = "How far it turns before it comes back. After a whole turn it goes on, round and round.";
        public const string TurnTime = "Time for a turn", TurnTimeHelp = "How long a whole turn takes.";
        public const string GroupAlong = "The whole group goes along", GroupAlongHelp = "Everything in its group moves together with it.";
        public const string InStep = "In step", InStepHelp = "Lets all of them begin at the same time.", OutOfStep = "Out of step", OutOfStepHelp = "Lets each of them begin at another time, by chance.";
        public const string PullStop = "Drag to where this end of its way is. The other end stays.", PullLine = "Drag to the line it turns around.", OtherStop = "The other end of its way. Drag it, or click to get the arrows there.";
        public const string MovingNow = "Moving", MovingNowHelp = "Objects that move by themselves. Click to choose all of them.";
        public const string Place = "Exact place", PlaceHelp = "Numbers for where it stands, and what it follows.";
        public const string Replace = "Replace with what you copied", ReplaceHelp = "Takes away what you have chosen, and puts a copy of the other in each place, facing the same way.";
        public const string LineUp = "Line up", LineUpHelp = "Point at a button to see in the city what it does, and click to keep it.";
        /// <summary>In the order of <see cref="Order"/>.</summary>
        public static readonly string[] LineUps = { "Same height", "Same way", "Upright", "In a line", "Even gaps", "Even slope", "Slope and lean" };
        public static readonly string[] LineUpsHelp =
        {
            "Lifts or lowers all of them to the height of the last one you chose.", "Turns all of them the same way as the last one you chose.", "Takes the lean away from each of them.",
            "Puts them in a straight line between the two that are farthest apart.", "Makes the room between them the same, from the first to the last.",
            "Their heights go evenly up or down from the first to the last.", "The same as an even slope, and each of them leans along it."
        };
        public const string TooFew = "Choose at least three things that stand apart from each other.";

        // The names of steps, as Undo shows them
        public const string StepOutside = "what Move It did", StepMod = "what another mod did";
        public const string StepMove = "move", StepTurn = "turn", StepSize = "size", StepShape = "shape", StepPicture = "picture", StepRepeat = "repeat", StepColor = "color", StepLook = "how it is seen", StepLayer = "layer", StepGroup = "group", StepLineUp = "line up", StepRow = "row", StepDiffer = "differ", StepWrite = "writing", StepNewText = "new text", StepNewField = "new colored field", StepDeleteText = "delete text", StepCopyText = "copy text", StepTurnText = "turn text", StepPlaceText = "move text", StepSizeText = "size of text", StepOrder = "order of texts", StepSameText = "the same text", StepTextColor = "color of text", StepFont = "font", StepBorder = "border", StepSwap = "put in its place", StepMovement = "movement", StepMake = "new object", StepCopy = "copy", StepDelete = "delete";
        public const string StepOutline = "draw its outline", StepFetch = "put in", StepCollect = "use the pictures in the folder";
        public const string StepCorners = "move corners", StepTurnCorners = "turn corners", StepSizeCorners = "resize corners", StepMerge = "merge corners", StepLineCorners = "line up corners", StepFlatten = "flatten corners", StepGroundCorners = "corners on the ground", StepHole = "take a side away", StepCenter = "middle", StepLay = "lay it on something";
        public const string TooMuchForCage = "There is too much in the cage to pull it. Choose fewer things.";

        // Things for every city
        public const string KeepThis = "Keep it for other cities", KeepThisHelp = "Puts a copy under My things, with its pictures, texts and movement. There you can take it in every city.";
        public const string KeptAs = "Kept as {0}. It is under My things, which you see when nothing is chosen.";
        public const string KeepAsk = "There is already something called {0} under My things.\n\nDo you want to replace it with this?", KeepYes = "Replace";
        public const string MyThings = "My things", MyThingsHelp = "What you have kept to use in every city, and what came with something from the Workshop.";
        public const string NothingKept = "There is nothing here yet. Choose something in the city, and click \"Keep it for other cities\" on the page More.";
        public const string FetchHelp = "Click to put it where you look.", FetchHomeHelp = "Click to put it where it stood in the city it comes from. Its maker wants it there.";
        public const string CameWith = "from the Workshop", NothingInIt = "nothing in it can be read", NoneShown = "cannot be shown", SomeShown = "{0} cannot be shown", LacksPictures = "lacks a picture or a font";
        public const string SearchThings = "Search in your things";
        public const string OtherChoices = "Other things you can do with it.";
        public const string WhereItStood = "Where it stood", WhereItStoodHelp = "Puts it where it stood in the city it comes from, and takes you there.", WhereILook = "Where I look", WhereILookHelp = "Puts it where you look, and not where its maker wants it.";
        public const string RenameKeptHelp = "Gives it another name.", DeleteKept = "Delete", DeleteKeptHelp = "Takes it away from My things. What you have put in your cities stays there.";
        public const string DeleteKeptAsk = "Delete {0} from My things?\n\nWhat you have put in your cities stays there, but the file cannot be brought back.";
        public const string ItsPage = "Its page in the Workshop", ItsPageHelp = "Opens the page of the package it came with.";
        public const string InPlaceOf = "In place of {0}", InPlaceOfHelp = "When {0} is in your hand and you press {1}, you get this and not a plain one.", InPlaceNoKey = "When {0} is in your hand, the key that opens the panel makes this of it. No key is chosen for that now.";
        public const string BrokenThings = "Files that cannot be used", BrokenThingsHelp = "They are empty, or there is something else in them: {0}";
        public const string ThingsFolder = "Open the folder", ThingsFolderHelp = "Opens the folder with your things. You can give the files to others, and put theirs in it.";
        public const string LookForThingsHelp = "Looks in the folder and in the Workshop again.";
        public const string FileFailed = "That could not be done. {0}";
        public const string LacksAll = "Nothing of it can be shown in this city.", LacksSome = "{0} of {1} cannot be shown in this city.";
        public const string LacksHelp = "The game has not loaded what it is made from. Get or turn on what is on the list, and load the city again from the main menu.", LacksLost = "{0} in its file cannot be read.";
        public const string PutRest = "Use the rest";

        // Sharing the city
        public const string ShareCity = "Share the city", ShareCityHelp = "What others need to see your objects as you do, when you put the city in the Workshop.";
        public const string NeedsOfOthers = "Packages they need", NeedsOfOthersHelp = "Packages from the Workshop that your objects are made with. Click to see them, and to copy the list for your description.";
        public const string OwnPictures = "Your own pictures", OwnPicturesHelp = "Only you have them. Others see the objects without them, until you send the folder along.";
        public const string OwnFonts = "Your own fonts", OwnFontsHelp = "Only you have them. Others see Arial, until you send the folder along.";
        public const string AllCollected = "{0}, in the folder", SomeCollected = "{0} of {1} not in the folder";
        public const string Collect = "Put them in a folder", CollectHelp = "Copies them to a folder for this city, and lets the city use the copies. Your own pictures stay where they are.";
        public const string SharedFolderHelp = "Opens the folder that you send along with the city.";
        public const string NothingOwn = "None of your own pictures or fonts are used, so there is nothing to send along.";
        public const string CollectedTitle = "Ready to share", CollectedOne = "{0} is in a folder called {1} now, and the city uses it from there.", CollectedMany = "{0} are in a folder called {1} now, and the city uses them from there.", SaveNow = "Save the city, so that it stays that way.";
        public const string OnePicture = "1 picture", ManyPictures = "{0} pictures", OneFont = "1 font", ManyFonts = "{0} fonts", And = "{0} and {1}";
        public const string HowToShare = "When you share the city, the game shows a window with a button that opens a folder. Click it, open \"Content\", and copy your folder into it before you click Share. Everyone who gets the city then gets your pictures, too. Do the same each time you update the city.";
        public const string InstalledFonts = "Fonts that are installed on your computer cannot come along. Those who do not have {0} see Arial.";
        public const string NeedsTitle = "What others need", NeedsWords = "Your objects are made with this. Those who do not have it cannot see them, so write it in the description of your city.";
        public const string NothingNeeded = "All objects are made with what everyone has, so others need nothing but this mod.";
        public const string OnlyHere = "Only you have this asset. Share it in the Workshop first.";
        public const string CopyList = "Copy the list", CopyListHelp = "Copies all names as links. Paste them in the description of your city.", ListCopied = "The list has been copied. Paste it in the description of your city.";

        // Shapes for other programs
        public const string InBlender = "Shape in Blender", InBlenderHelp = "Takes the shape to a file that Blender and other 3D programs can read, and back again.";
        public const string SendShape = "Take it out", SendShapeHelp = "Writes a file with the shape, and one with its picture. In Blender, choose File, Import, Wavefront.";
        public const string GetShape = "Bring it back", GetShapeHelp = "Reads the file again. In Blender you can move the corners as you like, but not add any or take any away.";
        public const string ShapeByItself = "When you export it from Blender to this file, it changes here by itself.";
        public const string ShapesFolderHelp = "Opens the folder with the files.";
        public const string ShapeWentOut = "It is in the file {0} now.", ShapeCameBack = "The shape has been read from {0}.", ShapeSame = "Nothing is different in {0}.", ShapeBroken = "There is no shape in {0} that can be read.";
        public const string ShapeAsk = "Another program has written the file {0}.\n\nDo you want to replace it? What was changed there is lost.";
        public const string ShapeTooMuch = "That is too much for one file. Choose fewer things.";
        public const string ShapeOther = "It has {0} corners and {1} triangles, but {2} and {3} in the file. Corners can be moved there, but not added or taken away.";
        public const string ShapeOthers = "{0} of them have another number of corners in the file. Corners can be moved there, but not added or taken away.";
        public const string WithMore = "{0} and {1} more";

        // When something is wrong with a whole city
        public const string OldModOn = "The old Procedural Objects is turned on, so this mod leaves the city alone. Otherwise both of them would show and save the same objects.\n\nTurn the old one off in Content Manager, under Mods, and load the city again from the main menu. Everything you made with it comes along.";
        public const string OldModRuns = "The old Procedural Objects was turned on when a city was loaded, and it is still running. Go to the main menu and load the city from there to see its objects with the new mod.";
        public const string Unreadable = "The objects in this city cannot be read, so they are not shown.\n\nThey stay in the city as they are, also when you save it. The game's log says more about it.";
        public const string PartlyRead = "Some objects in this city have something in them that this mod does not know. It was probably saved with a newer version.\n\nThe objects are shown, but you cannot change them here. They stay in the city as they are, also when you save it.";
        public const string NotShown = "Something went wrong, so the objects in this city are not shown.\n\nThey stay in the city, also when you save it. The game's log says more about it.";
        public const string PanelBroke = "Something went wrong in the panel, so it was closed.\n\nThe objects are still in the city, with what you have changed. Open the panel again to go on. The game's log says more about it.";
        public const string NotSaved = "The changes to the objects could not be saved. The city was saved with the objects as they were before.\n\n{0}\n\nWhen that has been put right, save the city again.";

        // What is missing
        public const string MissingTitle = "Missing in this city";
        public const string MissingHidden = "{0} of {1} cannot be shown, because the game has not loaded what they are made from.";
        public const string OnePlain = "1 object is shown without its picture or font.", ManyPlain = "{0} objects are shown without their picture or font.";
        public const string MissingStays = "Nothing is lost. They stay in the city as they are, and look right again when you add what is missing.";
        public const string NothingMissing = "Nothing is missing in this city.";
        public const string OneObject = "1 object", ManyObjects = "{0} objects";
        public const string ManyAssets = "{0} and {1} more";
        public const string NotHere = "Not on this computer.";
        public const string TurnedOff = "Turned off in Content Manager.", NextTime = "Turned on. Load from main menu.";
        public const string TurnOn = "Turn on", TurnOnHelp = "Turns it on in Content Manager. To see it, save the city, go to the main menu and load the city from there.";
        public const string TurnAllOn = "Turn all on", TurnAllOnHelp = "Turns on everything on the list that is turned off in Content Manager. To see it, save the city, go to the main menu and load the city from there.";
        public const string Changed = "Its author has taken out {0}.";
        public const string FromGame = "From the game or a DLC that is not turned on.";
        public const string OwnPicture = "Put the picture in the folder.";
        public const string PackPicture = "From the picture pack {0}.";
        public const string FontMissing = "A font. Arial is used instead.";
        public const string WorkshopHelp = "Opens its page in the Workshop. Subscribe there. When it has been downloaded, go to the main menu and load the city from there.";
        public const string FolderHelp = "Opens the folder for your own pictures.";
        public const string SearchHelp = "Looks for it in the Workshop.";
        public const string LookAgainHelp = "Looks for pictures and fonts again, without loading the city.";

        // For those who make assets
        public const string TiesTitle = "Corners that move together";
        public const string TiesOptionHelp = "The key that opens the panel in a city opens it in the asset editor.";
        public const string TiesNone = "Click a corner, hold Ctrl and click those that are to go along with it, or drag a frame around them.";
        public const string TiesSome = "Corners with the same color are pulled as one. Click a corner or drag a frame to choose some.";
        public const string TiesOne = "Hold Ctrl and click the corners that are to go along with this one.";
        public const string TiesMany = "{0} corners are chosen. A click with Ctrl adds one or takes one away.";
        public const string TiesGroup = "These {0} are pulled as one, by a dot at the large mark. Click another of them to put the dot there.";
        public const string TieThem = "Move together", TieThemHelp = "Whoever uses the asset pulls them as one corner. Enter does the same.";
        public const string PartThem = "Take apart", PartThemHelp = "Each of them can be pulled by itself again. Delete does the same.";
        public const string TieGroups = "Groups", TieGroup = "{0} of {1}", TieAllGroups = "{0} in all", TieNoGroups = "None yet";
        public const string TiesSaved = "It is saved together with the asset. The old Procedural Objects understands it too.";
        public const string TiesOther = "Only props and buildings can have their corners pulled. This asset is something else.";
        public const string TiesDecal = "A decal already has one dot at each of its corners.";
        public const string TiesShapeless = "The game does not tell how this asset is shaped.";

        // The button that opens the panel
        public const string OpenTip = "Procedural Objects ({0})", OpenTipNoKey = "Procedural Objects", OpenName = "Objects";

        // The page in the game's options
        public const string OptionsOpen = "Opening the panel";
        public const string OptionsFunctions = "What the panel can do";
        /// <summary>In the order of <see cref="Function"/>.</summary>
        public static readonly string[] FunctionNames = { "Move", "Turn", "Size", "Picture", "Color", "Text", "More choices", "Make plain shapes", "Layers", "Groups", "Line things up", "Repeat in a row or circle", "Make each a little different", "Measure", "Let things move", "Pull corners, edges and sides", "Keep things for other cities", "Take shapes to Blender and back", "Share the city with others", "In the asset editor: let corners of an asset move together" };
        public const string OptionsPanel = "The panel and the arrows";
        public const string OptionsLengths = "Lengths";
        public static readonly string[] LengthNames = { "Meters", "Feet", "Yards" };
        public const string OptionsRadians = "Angles in radians in place of degrees";
        public const string OptionsHelp = "Show help at the bottom of the panel";
        public const string OptionsAsk = "Ask before deleting";
        public const string AskNever = "Never", AskAlways = "Always", AskMany = "{0} or more at once";
        public const string OptionsArrowSize = "Size of the arrows: {0} %", OptionsArrowStrength = "Strength of the arrows: {0} %";
        public const string OptionsKeys = "Keys";
        public const string OptionsKeysHelp = "Click a key to choose another one. Backspace takes it away, and Escape keeps it. A key only does one thing, so whatever had it is left without.";
        public const string OptionsNoKey = "None", OptionsPress = "Press a key";
        public const string OptionsUsualKeys = "Back to the usual keys";
        /// <summary>In the order of <see cref="Command"/>.</summary>
        public static readonly string[] CommandNames =
        {
            "Open the panel", "Undo", "Redo", "Copy", "Paste where the mouse is", "Put the copy in place of these", "Make a copy beside it",
            "Do the last thing once more", "Delete", "Choose everything", "Step left", "Step right", "Step down", "Step up", "Step nearer", "Step away", "Put on the ground",
            "Change what a dragged thing follows", "Mirror", "Page: Move", "Page: Turn", "Page: Size", "Page: Picture", "Page: Color", "Page: Text", "Page: More",
            "Line up: same height", "Line up: same way", "Stand upright", "Line up: in a line", "Line up: even gaps", "Line up: even slope", "Line up: slope and lean",
            "Throw the dice again", "Make a group", "Take a group apart", "Measure",
            "Make an object of what is in your hand"
        };
        public const string OptionsButton = "Show a button in the city";
        public const string OptionsTake = "What can be clicked in the city, besides your own objects";
        public const string OptionsProps = "Props of the game", OptionsBuildings = "Buildings of the game";
        public const string OptionsOthers = "Other mods", OptionsForOthers = "Let Move It, Find It and other mods use your objects";
        public const string OptionsNew = "New objects";
        public const string OptionsNewFar = "Seen from", NewFarBySize = "By their size";
        public const string OptionsKeepColor = "A prop or building keeps the color it has in the city";
        public const string OptionsFlat = "A decal only paints the ground, and not what stands on it";
        public const string OptionsShow = "How objects are shown";
        public const string OptionsFar = "Seen from: {0} % of the usual distance";
        public const string OptionsLargest = "Largest side of a picture, in pixels";
        public const string OptionsLargestHelp = "A larger picture is made smaller when it is loaded. That saves memory on the graphics card.";
        public const string OptionsCity = "What a city needs";
        public const string OptionsTell = "Tell me when something is missing in a city";
        public const string OptionsMissing = "What is missing in this city?";
        public const string OptionsMissingHelp = "This can only be seen while a city is open.";
        public const string OptionsFolders = "Folders";
        public const string OptionsPictures = "Your own pictures";
        public const string OptionsCopies = "Copies of what the old mod has saved";
    }
}
