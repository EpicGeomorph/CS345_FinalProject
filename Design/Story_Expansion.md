# Story expansion: the logbooks, two paths and the newspaper ending

This is the agreed design for the next round of story and polish work. It adds a new level between Level 1 and
Level 2, reorders Level 2, splits the story into a right path and a wrong path, and replaces the Case Closed
screen with a newspaper verdict.

Names marked *(placeholder)* still need a final decision (see [Open items](#open-items)).

---

## 1. The story in one paragraph

Leonardo Divil, a journalist for *The Dirt Digger*, was about to publish a story on the Lombardi crime family.
Lombardi's men went looking for a mechanic to cut his brake line. They tried **Sal** *(placeholder)* first, but
Sal wanted too much money, so they went to **Joe**, who needed cash for his sick mother. Joe cut the line while
the car was in for a "fan belt". After the crash, before the police arrived, Lombardi's men took Leonardo's bloody
briefcase from the wreck and swapped its plate for a fake one, so the car couldn't be traced to the garage. In
Level 1 the car's inside shows where the briefcase sat and the plate's screws are new; in Level 3 the real plate,
`4KL 792`, is hidden on a table in the factory and the briefcase's files are in the cabinet. Whoever the player
accused is arrested after the Level 2 report. The detective has to see through the fake plate, find the shop
that worked on the car, follow the money to Lombardi, and send the right people to jail.

## 2. Level order

| Scene | Chapter card | What the player learns | Changes |
|---|---|---|---|
| `Tutorial` | PROLOGUE, The 99th Precinct | How to play | None |
| `Level_1` | CHAPTER 1, The Crash | It was no accident: the brake line was cut | Supervisor's last lines (§3) |
| `Level_1_5` | CHAPTER 2, The Logbooks | Which shop worked on the car. **The player commits to a shop.** | New level (§4) |
| `Level_2` | CHAPTER 3, the accused garage: "Joe's Mechanic Shop" or "Sal's Garage" | Who ordered it (waiter), who was paid (mechanic), where the money came from (address) | Reordered and split into two paths (§5) |
| `Level_3` | CHAPTER 4, The Factory | Lombardi's motive (the private files) | Theory evidence only (§6) |
| Ending | | The verdict | Newspaper ending (§7) |

`Level_2`'s chapter title names the garage the player accused in Level 1.5. It only repeats the player's own
choice, so it gives nothing away on either path.

## 3. Level 1: the only change

The Supervisor's closing lines change from "Lets ask the locals and see if they know anything" to point at the
mechanics:

> **Supervisor:** Brake lines don't cut themselves. Somebody had their hands under that car.
> **Supervisor:** Every garage in town logs every car that comes through. Start there.

`Levelhandler.NextLevel()` then loads `Level_1_5` after `Level_1`, and `Level_2` after `Level_1_5`.

## 4. Level 1.5: The Logbooks

Main Street again, dry, with Joe's garage, the restaurant (shut) and two more garages where the purple and green
apartment blocks stood. There are no interiors: the logbook is handed over, or found, at each garage's door. No new
art: every character reuses an existing sprite (§9).

### 4.1 The clues

**Police report.** The Supervisor hands it over at the start, and it's pinned to the case board. It says the wreck
is a **red hatchback** with plate **`5RT 403`**. That plate is fake: it appears in no logbook.

**The real plate is `4KL 792`.** Only the CCTV tape shows it, because the tape was recorded *before* the crash,
before anyone swapped the plate.

**The three logbooks.** Each one is an inventory item (like the press pass) that opens a ledger page of six rows:
date, plate, car, work. Each is pinned to the board when handed over and can be reopened from the inventory.

| Garage | Who hands it over | Key entries |
|---|---|---|
| **Joe's Mechanic Shop** | Nobody. The shop is shut, with a note on the door: "Closed today. At the hospital with Ma. Logbook's in the box." Interacting with the door opens the logbook. | `4KL 792`, red hatchback, **Nov 13** (the day before the crash), "Fan belt". This matches Joe's lie in Level 2: "I just fixed a fan belt." |
| **Sal's Garage** *(placeholder)* | Sal himself: "Logbook? Information costs money, Detective. Five bucks." | `4KL 7S2`, red hatchback, **Nov 15**, "Brake pads". The decoy: one character off, and dated *after* the crash, when the car was already a wreck. The word "brake" is the bait. |
| **Murphy's Motor Repair** *(placeholder)* | Murphy, Level 1's smoker in the green sweater | No red hatchback. Red sedans and blue hatchbacks only. |

The crash happened on the night of **Nov 14**. The CCTV clock now shows `NOV 14` next to the time, so the player can
compare dates.

### 4.2 Rumours

Every rumour is true, but none of them proves who cut the brakes. Their job is to push the player toward Sal and
away from Joe.

> **Civilian (Level 1's woman in the red dress):** Joe? Sweetest boy on this street. Fixed my husband's truck and
> wouldn't take a dime. His ma's real sick. He's been working nights to pay the doctor.
>
> **Murphy, handing over his logbook:** Between you and me? Look at Sal's. Sal'd sell his own mother's tyres for a
> buck. Saw him talking to some men in nice suits last week.

Murphy's line is true: those men were Lombardi's, making Sal the offer he turned down.

### 4.3 Flow

1. **Supervisor briefing:** hands over the police report. Quest: *Check the garage logbooks.*
2. **The player reads all three logbooks.** Nothing matches `5RT 403`.
3. **Quest:** *None of the logs match. Is there another way to see that plate? (TAB)*
4. **The CCTV tape.** The tape's card on the case board already replays it. On a replay, **Space** pauses the tape.
   Paused in the two seconds the wreck sits under the street lamp after the impact (headlights out, rear plate in
   the light), **E** enhances the frame: the rear plate, `4KL 792`, fills the screen and a **Plate 4KL 792** card is
   pinned to the board. Paused anywhere else, the tape says "too dark to read the plate". The plate is read after
   the crash, but before the camera's signal cuts out and before anyone swaps it. The tape is grey-green, so the
   colour comes from the police report, not the tape.
5. **Quest:** *Match the plate to a logbook, then tell the Supervisor.* This appears once all three logbooks and the
   plate are on the board.
7. **The accusation.** It's a choice in the Supervisor's conversation:
   > **Supervisor:** So, which garage had our car?
   > - Joe's Mechanic Shop
   > - Sal's Garage
   > - Murphy's Motor Repair

   - **Murphy's:** "Their log doesn't even list a red hatchback. Look again." The question repeats. This only rules
     out an impossible answer, so it gives nothing away.
   - **Joe's or Sal's:** "Then that's where we start." The Supervisor reacts **exactly the same** to both. The choice
     is locked in, and the level ends.

### 4.4 No theory card in this level

Every other chapter has a theory that turns CONFIRMED on the case board. This one doesn't: a theory that confirmed
the right logbook would give the answer away. The board still collects the police report, the three logbooks and
the Plate Still.

## 5. Level 2: the waiter, then the garage

The waiter now comes first, then the mechanic the player picked. The mechanic hands over the address.

### 5.1 Both paths

1. **Supervisor briefing** (rewrites `InitChat`):
   > **Supervisor:** Captain's given us the go-ahead. Divil had dinner on Main Street the night he died.
   > **Supervisor:** Start at the restaurant. Someone there might've seen something.

   Only the restaurant door opens. Quest: *Talk to the waiter.*
2. **The waiter** (rewrites `StarterWaiterChat`; `FinalWaiterChat` is no longer needed):
   > **Waiter:** That journalist? He ate here the night he died. Two men in suits sat at the next table.
   > **Waiter:** I heard one say, "The rat's been asking too many questions. Boss wants him squished."
   > **Waiter:** The other said they had "a grease monkey who'd take care of his brakes, for the right price."

   The player now knows someone ordered the killing and a mechanic was paid. The waiter doesn't name the
   mechanic, so this works on both paths. **Waiter's Tip** is pinned. Quest: *Find the mechanic.* The door of the
   garage the player picked opens. The other garage stays shut.

### 5.2 Right path: Joe

Joe's current conversation (`MechanicChat`) already fits and stays almost as is: the red hatchback, "I just fixed a
fan belt", the brake line picture, the confession, his sick mother, "Some fat mobster, I think his name was
Lombardi". It gains an ending:

> **Player:** Where'd they pay you?
> **Joe:** The old factory by the docks. They wrote it down. Here, take it. I don't want it.

He hands over the existing address note. **Joe's Confession** is pinned.

### 5.3 Wrong path: Sal

Sal's Garage stands on Main Street too. Inside it reuses Joe's interior, and Sal has his own conversation. He's written to *look* guilty
without confessing:

> **Sal:** Sal's Garage. Make it quick.
> **Player:** Did you work on a red hatchback recently?
> **Sal:** I work on a lot of cars. My memory's expensive.
> **Player:** *(Show him the brake line cut picture)*
> **Sal:** ...Alright. Some suits came by last week. Wanted a brake job done quiet.
> **Player:** And you took it.
> **Sal:** We had a disagreement about the price. That's all I'm saying without a lawyer.
> **Player:** Who sent them?
> **Sal:** Lombardi's crew. Everybody knows who those suits work for.
> **Player:** Where do I find them?
> **Sal:** That information costs extra.
> **Player:** So does twenty years in prison.
> **Sal:** ...Fine. They told me where to pick up the money. Here.

He hands over the same address note. **Sal's Statement** is pinned. Everything he says is true. He never says he
refused, so the player leaves sure they have their man.

### 5.4 Both paths: the end of Level 2

The player inspects the address note, completes the theory (§6), and the Supervisor's closing conversation
(`FinishedChat`) appears. That conversation has one line that only fits the right path ("He confessed didn't he?"),
so the wrong path gets its own version of that exchange:

> **Supervisor:** What do you mean "not yet"? Did he confess?
> **Player:** Near enough. He knew where the mob pays its help.

The rest is shared: "He was bribed by a mob boss", the address, "It's time to go arrest this mob boss."

## 6. Case board theories

The claim texts are written so they hold on both paths. Only the evidence that proves a claim changes.

| Chapter | Theory | Claims and evidence |
|---|---|---|
| Level 1 | This was no accident. | Unchanged |
| Level 1.5 | None (§4.4) | |
| Level 2 | Someone paid for this. | "Someone ordered the killing." ← Waiter's Tip<br>"A mechanic was offered money for the job." ← Joe's Confession **or** Sal's Statement<br>"The money leads to one address." ← the address note |
| Level 3 | Lombardi had him killed. | Private Files, plus Joe's Confession **or** Sal's Statement |

The game remembers which garage the player accused from Level 1.5 until the ending (`Accusation`). Reopen the Case
sends the player back to Level 1.5, where they accuse again.

## 7. The newspaper ending

After Level 3, the screen fades to black and a front page of *The Dirt Digger* slides in.

### Right path (Joe)

> **LOMBARDI CONVICTED IN JOURNALIST'S MURDER**
> *Mechanic's confession seals the case against the crime boss.*
>
> Below it: **"THE LOMBARDI FILES" by Leonardo Divil.** The story he died for is finally printed.

Then the **CASE CLOSED** stamp, with **Play Again** and **Quit**.

### Wrong path (Sal)

> **MECHANIC JAILED FOR JOURNALIST'S DEATH**
> *Crime boss walks free. "The files prove a grudge, not a murder," judge rules.*

Why it falls apart: nobody ever admitted cutting the brakes on Lombardi's orders. Sal swore he turned the job down,
which was true. The jury convicted him on what was left (a red hatchback in his log, he knew the mob's address),
and without a confession Lombardi's lawyers got him off.

Then a short closing card:

> *Across town, Joe pays for his mother's medicine. In cash.*

Then the stamp **CASE CLOSED: THE WRONG MAN**, with **Reopen the Case** and **Quit**. Reopen the Case loads
`Level_1_5` with the case board as it was when that level first started.

## 8. Rules that keep the wrong path hidden

The wrong path has to feel exactly like the right one until the newspaper:

- The Supervisor reacts the same to Joe and Sal (§4.3).
- No theory card in Level 1.5 (§4.4).
- Level 2's chapter title only names the garage the player chose (§2).
- Theory claims are worded to fit both paths (§6).
- Level 3 never mentions the mechanic. (It already doesn't; keep it that way.)
- No hints anywhere.

## 9. Work list

All dialogue uses the existing DialogueEditor system (`NPCConversation`, `ConversationStarter`, node events calling
handler methods), so every conversation can be opened and edited in the node editor window.

### Code
- `Levelhandler`: the new scene order.
- **New** `Level1_5Handler`: quest steps, handing over the report and logbooks, unlocking the accusation.
- **New** `Accusation`: the accused garage, kept across levels.
- `CctvTape`: pause and enhance on replays; the date on the clock; a small plate on the car.
- `Level2Handler`: restaurant first, then the accused garage; Joe or Sal behind the counter; the two closing
  conversations.
- `CaseTheory`: new Level 2 claims; a claim can name a different card for the wrong path.
- `Testimony`: add Sal's Statement.
- `ChapterCard`: renumbered chapters, the new Level 1.5 card, and a Level 2 title that follows the accusation.
- `CaseClosedScreen`: the newspaper ending with both versions and Reopen the Case.
- `CaseBoard`: a level played again starts from the board it first opened with.
- `StreetLights`: signs are found by the shop's object name, so the three garages share one sprite.

### Items
- `Level1_5_PoliceReport`, `Level1_5_JoesLogbook`, `Level1_5_SalsLogbook`, `Level1_5_MurphysLogbook` in
  `Assets/InvItems`, each with a ledger-page inspect view in `Assets/Fabs/InspectViews`.

### Scenes and dialogue
- `Level_1`: the Supervisor's closing lines.
- `Level_1_5`: Main Street with Sal's and Murphy's garages; conversations for the Supervisor (briefing and
  accusation), Joe's shop door, Sal, Murphy and the civilian.
- `Level_2`: Sal's and Murphy's garages on the street; rewritten `InitChat` and `StarterWaiterChat`;
  `FinalWaiterChat` removed; `MechanicChat` extended; Sal and `SalChat` in the garage interior;
  `WrongManFinishedChat`.
- `Level_3`: no dialogue changes.

### Art (no new art; everything reuses what's in the project)

| Needed | Reuses |
|---|---|
| Three garage fronts | The mechanic shop sprite (`MechanicStore`), each with its own sign from the existing sign system |
| Sal's interior (Level 2) | Joe's interior: whoever was accused stands behind the counter |
| Sal | `NPCs/captainimage`, Zach's drawing of a man in a blue cap and overalls behind a counter |
| Murphy | Level 1's smoker (`Map/Civ1`, portrait `Civ2Icon`) |
| The civilian | Level 1's woman in the red dress (`Map/Civ2`, portrait `Civ1Icon`) |
| Logbook and police report icons | `Items/SmallNotebook`, tinted per garage |
| Logbook pages, newspaper, closing card | Built from UI panels and text, no images |

The four other character sprites (`Level3Witness1`, `Level3Witness2`, `DeeRat`, `AimaMobster`) are Lombardi and his
goons in Level 3, so they aren't reused here: seeing a goon earlier as a friendly local would confuse the player.

## 10. Testing

Play the whole game three times from the main menu:

1. **Right path:** accuse Joe. The newspaper convicts Lombardi and prints Leonardo's story.
2. **Wrong path:** accuse Sal. Levels 2 and 3 never give it away. The newspaper jails Sal and frees Lombardi, the
   closing card shows Joe, and Reopen the Case returns to Level 1.5 with the board as it was.
3. **After reopening:** accuse Joe and reach the right ending, with no leftover Sal evidence on the board.

Also check that Murphy's loops back to the question, that pausing the tape anywhere but under the lamp gives "Too
dark to read", and that the accusation stays locked until all three logbooks and the Plate Still are on the board.

## Open items

1. **Names:** Sal, Sal's Garage and Murphy's Motor Repair are placeholders.

Decided: no new art (§9), Sal's shop reuses Joe's interior, Sal uses Zach's counter drawing, and Level 1.5 is dry.
