# Millbrook Biscuit Works

Millbrook is a fictional British works inspired by Huntley & Palmers in Reading. The shift focuses on the work of inspecting butter rounds and packing a rail order while a colleague takes a break.

## What comes from the records

[Reading Museum’s account of biscuit machinery](https://www.readingmuseum.org.uk/online-exhibitions/huntley-palmers-history/4-factory/mechanical-biscuit) describes cutters stamping out dough, trays carried to travelling ovens and a lift taking the bake upstairs for sorting and tin packing. Workers removed broken and overbaked biscuits. [The museum’s transport history](https://www.readingmuseum.org.uk/online-exhibitions/huntley-palmers-history/4-factory/transporting-biscuits) documents the factory’s own rail sidings.

[The history of the first tins](https://www.readingmuseum.org.uk/online-exhibitions/huntley-palmers-history/3-biscuit-tins/first-huntley-palmers-tins) explains why a rectangular footprint replaced a square one for better use of railway wagon space. Millbrook translates that problem into a small wooden case the player can see on the bench. Both shapes hold the same batch in the game. The two and three tin capacities are design choices.

The [University of Reading catalogue, page 148](https://collections.reading.ac.uk/special-collections/wp-content/uploads/sites/5/2020/01/Huntley-and-Palmer_HP.pdf#page=148) lists *The Royal Baker* (HP 1011) and *A Name to Remember* (HP 1009) with transcripts. The catalogue and museum descriptions informed the design. A detailed reconstruction would require further records and a dated floor plan.

## Autonomous tour

[Morning shift in 1.41](../output/quest/Simulator-1.41.0/Morning-Shift.mp4) uses a fixed early daylight treatment. Three station clocks start from 07:15 plus elapsed production time, including the warm-up. Time freezes on the map. Window light and oven spill are simulated in the tour shader. The shadows are approximate and do not track people. The clocks and sound effects follow the simulation. Each batch triggers its own press and tin sounds, and each case triggers one wagon landing. The preview mixes these events and ambience separately from headset playback.


The [three-floor tour](../output/quest/Simulator-1.40.0/Millbrook-Products.mp4) opens mid-shift in Mixing. Two staircases and bridges connect the decks inside a 75 × 40 m footprint. Open the [map](../output/quest/Simulator-1.41.0/works-map.jpg) to pause and jump between departments.

- **Ground floor** — Goods in receives grain, baking ingredients, tinplate and packing stock. The tin shop presses tins and sends them upstairs. Stores receives finished cases and the railway takes six at a time.
- **Top floor** — The mill supplies flour to the mixers. Follow the trays through the bakehouse to the transfer down to cooling.
- **Middle floor** — Fans cool the biscuits before finishing and inspection. The chocolate curtain and cream pipes operate only for their own recipes. Packing needs both accepted trays and empty tins. Four filled tins make a case. Empty trays return to the bakehouse.

### Four products and shared equipment

Each lot represents 15 biscuits. These game quantities are in grams. The model treats one grain portion as the flour needed by one recipe and reserves finishing stock when the tray enters the oven.

| Product | Flour | Butter | Sugar | Additional ingredients | Process |
| --- | ---: | ---: | ---: | --- | --- |
| Chocolate digestives | 150 | 45 | 30 | 60 chocolate | Coating curtain |
| Butter rounds | 135 | 75 | 30 | — | Scalloped rotary stamp |
| Cream sandwiches | 165 | 45 | 45 | 45 cream | Filling and top biscuit |
| Ginger biscuits | 150 | 30 | 15 | 6 ginger, 45 syrup | Spiced dough |

The shared oven belt pitch varies with the incoming recipe. Every seventeenth tray contains a broken biscuit. Inspection diverts the whole tray’s contents to rework and queues the same recipe again. Its empty pan returns. One good tray uses a pressed tin, paper liner and label. Four tins of the same kind fill a case. Each customer orders two chocolate cases, one butter, one cream and two ginger. Their production sequence rotates. A six-case order contains 360 biscuits. The order ships when the loaded train clears the platform.

The [batch book](../output/quest/Simulator-1.41.0/works-book.jpg) records the grain delivery, recipe, production date, stage, tin, case and customer. It retains the most recent 512 lots in memory. The opening stock is reserve grain. The factory starts 328 simulated seconds into a fictional shift and resets on leaving the tour. No warehouse career data is required.

The [office](../output/quest/Simulator-1.41.0/works-office.jpg) displays packed biscuits, inspection yield, packing rate relative to nominal capacity since shift start, free supplies, crew, open orders and wagon loads. Sample counters show packed and shipped tins. The wall signs in each department show local production totals. The [48-second preview](../output/quest/Simulator-1.40.0/Millbrook-Products.mp4) uses Unity camera cuts, skips between batches and a mix of the game's machinery sounds.

The 24 workers follow assigned movements. The simulation tracks batches and 72 reusable trays. It condenses some transfers, and the racked stock is scenery. The layout, timings, inspection rejects and capacities are design choices.

The [Unity checks](../output/quest/Simulator-1.41.0/editor.log) cover both staircases in both directions, map travel, the separate packing shift and a 20-minute production test plus separate butter, tin and railway interruptions. They also verify ingredient use, the 160-second marker journey and complete customer orders including rejected tray replacements. Totals include a warm-up period.

## Separate packing shift

The 30 by 20 metre hall has two raised galleries and an open central bay. This is an imagined mid-century building. The walkable aisle keeps the operator clear of the machinery. The Works map offers three ground-floor stations and a fixed lookout above the aisle. It pauses the simulation while the player chooses a destination. Stairs, upper storage and the inside of the wagon remain scenery.

| Department | Current simulation |
| --- | --- |
| Stores | Four batches of ingredients at opening. At one remaining batch a delivery of three starts automatically and arrives 18 seconds later. The barrels and sacks are decorative. |
| Mixing | A player can cover one batch. Two measures of flour, one of sugar and one of butter enable a nine-second mix yielding three trays. These are simplified game quantities. Stock is consumed once when the mixer starts. |
| Shaping | A cutter stamps the tray at the entrance to the oven run. Cutting shares the oven cycle. |
| Baking and cooling | A twelve-second oven run feeds a twelve-second lift cycle. The transfer from the gallery to the two-place cooling rack is condensed. A full rack stops new trays entering the oven. The red strip and the bench message identify player batches. |
| Sorting and packing | Each tin presents three sample biscuits. Replacing defects and closing the lid advances a six-tin order. A four-tin queue can stop the baker. The bench reports first-pass quality and pace. |
| Rail dispatch | A porter collects individual tins. Each full case travels to a hoist, which loads a stationary wagon. The carriage book updates after the twelve-second transfer. Crew and player orders are counted separately. |

The three conveyor runs serve the oven, the U-shaped packing line and the siding. Each worker takes six seconds each way. The shift begins with six trays in the bakery and three tins on the line. Automatic mixing keeps the crew supplied unless the player holds the next mix. A full six-tin cycle starts with five defective biscuits across four tins. Elsie may have replaced some in the first tin before you take over. Defects follow a repeatable pattern so the two tin choices can be compared. The dimensions, timings, capacities, recipe and defect frequency are gameplay settings.

## Assets

Poly Haven releases its assets under [CC0](https://polyhaven.com/license). The project includes the 1K diffuse maps, with mipmaps and a 512 px Android import limit.

| File in Assets/Resources/Finishes | Source | SHA-256 |
| --- | --- | --- |
| mill-brick.jpg | [Brick Wall 02](https://polyhaven.com/a/brick_wall_02) · [map](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/brick_wall_02/brick_wall_02_diff_1k.jpg) | e80aad85ff49b70af5e554d28adf1009adca409fe5d89c2647595254f972df9c |
| mill-oak.jpg | [Wood Table 001](https://polyhaven.com/a/wood_table_001) · [map](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/wood_table_001/wood_table_001_diff_1k.jpg) | 460dd08d240f4a1f02982415048c3c5c200f385db212da18dc7e2df68bf4d0be |

The workers reuse the [existing character assets](EQUIPMENT.md) with new coats and caps. The biscuits, tins, case, machinery and building are generated in Unity. Tools/render-packing.py synthesises the motors, rollers, scoops, lid clicks and goods-office bell.
