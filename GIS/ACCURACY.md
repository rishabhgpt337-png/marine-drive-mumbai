# Marine Drive geographic accuracy

Road geometry and geographic files © OpenStreetMap contributors. The source extract and transformed database in this folder are available under the [Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/) (also included as ODbL.html). See [OpenStreetMap copyright](https://www.openstreetmap.org/copyright).

## Data lineage

The [OpenStreetMap map API extract](https://api.openstreetmap.org/api/0.6/map?bbox=72.809,18.921,72.827,18.960) supplied 22 selected ways in order along the seaward carriageway from a Nariman Point turning link on Sir Dorab Tata Road to Marine Drive by Chowpatty. The extract used here, source.csv, preserves way IDs, node IDs, coordinates and lane counts in path order. Only the seaward endpoint of the first cross-link is used. This project downloads no satellite imagery or proprietary map models.

project.py projects the sampled way onto local east and north axes in meters, using the WGS84 prime vertical and meridional radii at the first point (18.9263128° N, 72.8191088° E). It spaces samples along the curve and smooths minor mapping kinks for stable vehicle physics. It shifts the line inland by an estimated 5.25 m to approximate the median and re-centers it at local zero. The exported chainage is 0 to 3840 m, every 16 m. The 8 m remainder is omitted. Run the script with Python and NumPy to regenerate centerline.csv and the coordinate table in Coast.cs.

## Scope and uncertainty

The horizontal road curvature follows OSM. Three lanes in each direction are representative of the majority of the Marine Drive tags. Sir Dorab Tata Road is extended to the same cross-section for uninterrupted gameplay. Horizontal deviations are expected from that simplification, the filtering and the estimated median offset. Lane and footpath widths, height, beach extent, seaward defenses, crossing positions, street furniture, palms, buildings, side streets and the surrounding landscape are procedural estimates. The southern NCPA grounds and northern continuation past Chowpatty are outside the alignment. This is a level for exploration, without survey or navigation accuracy.
