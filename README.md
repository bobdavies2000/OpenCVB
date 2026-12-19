**December 18, 2026 Options.vb, SteadyCam, TreeView, Depth Masks, Disparity, Oak-D**

-   There are over 1600 algorithms in various stages of development.
    -   1637 algorithms will be visible in the user interface
    -   Total source lines for visible algorithms: 61697
    -   XR\_ Reference algorithm count: 884
    -   Cursor.ai algorithms: 82
    -   Average lines per visible algorithm: 37
    -   Algorithm groups: 196
-   Removing the C++ code prompted a review of Options.vb.
    -   The review meant 2000 lines of code were commented out.
    -   Number of lines per algorithm dropped.
-   The SteadyCam_Basics algorithm is now an optional task algorithm.
    -   Only algorithms that need it should call the constructor.
    -   It improves the frame rate and the M value can then be shared.
-   OpenCVB was upgraded to the latest OpenCVSharp [**5.1.0.20261212**](https://github.com/shimat/opencvsharp/releases/tag/5.1.0.20261212)
    -   StereoLabs C\# interface was also upgraded.
-   The performance statistics presented in TreeView were corrected.
    -   The previous values were relatively correct but are now precise.
    -   “Wait for Input” values are now sorted in with other percentages.
-   Non-zero depth data can be classified in 2 ways.
    -   It can be always present or occasionally present.
    -   Depth_MaskUnstable builds a mask for occasionally present depth.
        -   Maximum depth value is saved for pixels that are later zero.
    -   Depth_MaskStable builds a mask of depth data is always present.
-   Disparity_Basics builds a disparity map for left/right translations.
    -   The disparity map allows easy translation from right to left.
-   Depth_Sigma limits depth outliers based on the standard deviation.
-   Disparity images are now available for RealSense, Orbbec, and ZED cameras.
-   Oak-D camera support has been restored – including disparity support.
    -   Oak-D 3 camera tested and working.
    -   Oak-D 4 camera untested yet. (Special network adapter required.)
-   Orbbec camera is now properly syncing the RGB and Left/Right images.
    -   The infrared vixels were turned off for the Orbbec cameras.
-   LeftRight_Lines finds lines in the left and right images for all cameras.
-   .

**December 9, 2026 – C++ Supprt, Oak-D**

-   There are over 1500 algorithms in various stages of development.
    -   1598 classes will be visible in the user interface
    -   Total source lines for visible classes: 61963
    -   XR\_ Reference algorithm count: 888
    -   Cursor.ai algorithms: 74
    -   Average lines per visible algorithm: 38
    -   Algorithm groups: 194
-   Removing C++ support significant reduces the number of algorithms.
    -   The C++ support was not used or essential to further progress.
    -   Only the C++ version of the depth colorizer was used – now replaced.
    -   Removing C++ support simplifies installation and maintenance.
    -   OpenCV C++ is the most time-consuming part of installation.
    -   CPP_Native project is present but unused.
    -   About 200 algorithms were commented out.
    -   The removed algorithms are now comments and not compiled.
-   Oak-3 and Oak-4 camera support is temporarily dropped as well.
    -   It was dependent on the C++ OpenCV download.
    -   RealSense, Orbbec, StereoLabs camera still supported

**December 8, 2026 – Neighbors, RedColor, RedData**

-   There are over 1700 algorithms in various stages of development.
    -   1777 classes will be visible in the user interface
    -   Total source lines for visible classes: 68963
    -   XR\_ Reference algorithm count: 1011
    -   Cursor.ai algorithms: 75
    -   Average lines per visible algorithm: 38
    -   Algorithm groups: 202
-   Neighbors are found for RedColor cells using their contour.
    -   A thick line of the contour creates a mask that can find the neighbors.
        -   A thick contour is drawn in an empty Mat to create a mask.
    -   CalcHist with the mask using the index map identifies neighbors.
    -   Neighbor_Basics processes a single RedColor cell at a time.
    -   Neighbor_UpdateAll adds a neighbor list to each cell’s info.
-   RedColor_Basics now creates a contour outline for each cell in dst1.
    -   Thin lines are actual edges while thicker lines are the result of shading.
-   More features for each cell are available in the rcData structure.
    -   The grayscale average, min, and max are computed for each cell.
    -   RedC_Data updates the cell’s age and maxDStable.
        -   MaxDStable is a maxDist variable that remains in the cell.
    -   RedC_Data also maintains the neighbor list for each cell.

![](media/9051eb276458c6eaedc19276cf6dcbba.gif)

**Neighbor_Basics:** *The lower left view shows the RedColor (reduced color) cells. Clicking on a cell in the lower left will show the selected cell and its neighbors in the lower right. The text displayed in the lower right describes the features of the selected cell.*

**November 23, 2026 – TreeView, RedCloud, RedColor, RedCC, Pause/Run, Palettes, Color8U, ColorMap**

-   There are over 1700 algorithms in various stages of development.
    -   1742 classes will be visible in the user interface
    -   **Total source lines for visible classes: 67435**
    -   **XR\_ Reference algorithm count: 984**
    -   **Cursor.ai algorithms: 76**
    -   **Average lines per visible algorithm: 38**
    -   Algorithm groups: 203
-   TreeView form was reorganized; Task algorithms are shown with a different heading.
    -   The “_TA” suffix is no longer needed as task algorithms are shown separately.
    -   Algorithms called by the active task show up at the bottom of the TreeView.
-   RedCloud algorithms classify pixels by depth, RedColor by color, and RedCC by both.
    -   Sample output of the RedCC_Basics is shown below.
    -   RedCC is the combination of RedCloud and RedColor.
    -   RedColor is the most important of the 3 and is currently used by all 3.
-   An improved RedCloud_Basics replaces the older version (now RedCloud_Contours.)
    -   The result is a lot fewer RedCloud cells and they are more stable.
    -   Only the largest cells are included based on size.
-   A pause/run button has been returned to the main toolbar for OpenCVB.
    -   It is useful to stop the updates so the image can be explored.
-   The global options for the color map are now honored when applying a palette.
    -   The “Palette” selection is in the upper right corner the global options.
-   The Color8U_Basics algorithm is now a task algorithm.
    -   It is widely used and making it a test algorithm means less code.
    -   The cost to build the Color8U output is relatively small.
-   Colors are used more consistently RedColor_Basics and similar algorithms.
    -   A consistent random seed builds the same color map on all runs.
    -   Using the predefined color maps produces too many similar shades.

![](media/71978f6306c5d17219203c7e67b7779c.png)

**OpenCVB TreeView:** *The TreeView has been updated to separate task algorithms from algorithms associated with the active algorithm. Task algorithms are tasks which are always run on the current frame. In the example above all the task algorithms are under the highlighted heading at the top. In this case, the current algorithm is calling the 2 algorithms highlighted at the bottom. In addition, in the lower right, the currently selected algorithm is emphasized with a bold font along with its CPU utilization. It is no longer necessary to select the TreeView form to see the currently selected algorithm.*

![](media/d6b747e9473cac7c5afc44ad34c942e3.png)

**RedColor_Basics :** *Stability and reduced noise enhance the value of RedColor_Basics. The lower left image shows the main objects found with depth. The lower right image shows the details of the currently selected cell. Note the new Pause/Resume button – the leftmost button of the toolbar.*

**November 6, 2026 – ReadMe Change, Task Algorithms, TreeView, RedColor_Basics**

-   There are over 1700 algorithms in various stages of development.
    -   Readme.md had to be trimmed – too big lately…
    -   Readme_TLDR.md is the old version if you have the patience.
-   The UI_Generator report:
    -   1722 classes will be visible in the user interface
    -   Total source lines for visible classes: 66142
    -   XR\_ Reference algorithm count: 975
    -   Cursor.ai algorithms: 74
    -   Average lines per visible algorithm: 38
    -   Algorithm groups: 203
-   FeatureLess_Basics and Delaunay_FeatureLess are now task algorithms.
    -   These algorithms allow each RedC cell to be tracked.
    -   The color of the cell is used to confirm the tracking results.
    -   On the heartbeat, the colors are reset along with the ID.
-   An improved TreeView display now handles duplicate references to algorithms.
    -   Duplicate algorithms exist when multiple algorithms call the same algorithm **.**
    -   The context of the duplicate algorithm is maintained and correctly displayed.
    -   TreeView code is now much simpler to read and review.
-   Task algorithms may be selected as the current active algorithm.
    -   Rather than rerun the algorithm that has already run, just present results.
    -   A list of task algorithms is now maintained in MainUI.vb.
-   RedC cells are the combination of RedColor cells connected to a Delaunay cell.
    -   Colors and map are consistent for the duration of the heartbeat.
-   RedColor_Basics merges the cells with the same ID.
    -   The ID is assigned based on the Delaunay_FeatureLess.
    -   The color cells are all still available in addition to the merged cells.

![](media/3a7fab3ce7421f56eb7dab68a8d67f3f.png)

**RedColor_Basics:** *The RedColor_Basics algorithm consolidates cells based strictly on color. The featureless cells in combination with a Delaunay map provide the means for combining cells. Click on the TreeView entries for FeatureLess_Basics and Delaunay_FeatureLess to see how this is done. The updated FeatureLess_Tracker visualizes the mechanism involved. The older version of FeatureLess_Tracker is shown below.*

**October 15, 2026 – FeatureLess Cells, Air Gap Cells, Line_Basics, Octree, Rasterization, Intensity Transform, LineIterator, Guided Filter, “XR_”**

-   There are over 1700 algorithms in various stages of development.
-   The (updated format) UI_Generator report:
    -   1737 algorithms will be visible in the user interface.
    -   Total source lines for algorithms: 66,319
    -   XR\_ algorithms (Reference) algorithms: 994
    -   Cursor.ai algorithms: 67
    -   Average lines per visible algorithm: 38
    -   Algorithm groups: 205
-   FeatureLess_Tracker is a simpler solution to tracking featureless regions.
    -   Each featureless region becomes a Delaunay cell.
    -   A new Delaunay map is created after a heartbeat for each featureless cell.
    -   The Delaunay map helps identify a cell even when there is motion.
    -   See the image below to understand further the value of the Delaunay map.
-   The tracked featureless cells contribute to the RedC_Basics results.
    -   The air gap between featureless cells contains features and edges.
-   Line_Basics has long been a task algorithm that is run on every frame.
    -   An improved usage means only algorithm using lines will activate it.
    -   Several algorithms may invoke Line_Basics so it is shared automatically.
    -   Line_Basics is still a task algorithm but active only when needed.
    -   Task algorithms are not typically expensive but may use the same treatment.
-   Some simple examples of Octree and rasterization were added in Octree.vb.
    -   Some SharpGL algorithms were also added to display the results.
-   An intensity transform algorithm was added and is currently the grayscale default.
    -   It appears to get better segmentation and will continue to be evaluated.
-   The “LineIterator” algorithm was added to identify pixels in a line.
-   OpenCVSharp version was upgraded to the latest version.
-   The XimgProc::GuidedFilter was added to possible use filling depth data gaps.
    -   It is not being used yet to produce the depth data in other algorithms.
-   All the XR\_ algorithms are now enabled and available in the user interface.
    -   XR\_ algorithms are mostly for reference but can be reactivated again.
    -   By enabling and testing XR\_ algorithms, they can be easily reactivated.

![](media/4502598e818d7636b49cb20304ed7f5e.png)

**FeatureLess_Tracker:** *The lower left image shows the identified featureless cells. The lower right image overlays the featureless cells on a Delaunay subdivision of the image using the maxDist for each cell. MaxDist is defined as the interior point farthest from the edges of the cell. The Delaunay cells allow each featureless cell to be tracked during camera and scene motion. The Delaunay cells are updated on the heartbeat.*

![](media/c6c467a523d329b7aa345f4d0311627c.png)**RedC_Basics:** *The lower left image maps all the featureless cells as well as air gap between featureless cells. The air gap is segmented by color as in previous versions. The colors of the featureless cells are much more consistent while all other cells frequently change color and shape as in previous versions. The age is shown for featureless cells.*
