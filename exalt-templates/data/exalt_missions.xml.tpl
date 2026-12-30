<?xml version="1.0" encoding="utf-8"?>
<Missions>
  <Season id="59" name="The Frozen Winter" tree="Frostbound Trials" active="winter">
    <Mission id="11" bxp="2000" name="Ten Winters of Wonder (Repeatable)" desc="Defeat 100 Enemies from Eternal Frost biome" interval="18">
      <Cond type="KillBiome" target="Eternal Frost" amount="100" display="Kill 100 Enemies from Eternal Frost biome" />
      <Reward item="Oryxmas Mystery Loot Chest I" amount="1" />
    </Mission>
  </Season>
  <Season id="55" name="" tree="The Whispers of Skuld" active="Twilight of the Mad God">
    <Mission id="4" bxp="2000" name="The First Signs (Repeatable)" desc="Defeat Adept Encounters in Realm" interval="18">
      <Cond type="KillEncounter" target="Adept" amount="5" display="Kill 5 Adept Encounter" />
      <Reward item="Loot Drop Potion" amount="1" />
    </Mission>
    <Mission id="9001" bxp="1750" seasonal="true" name="The Whispers Multiply (Repeatable)" desc="As a seasonal character defeat Adept Encounters in Realm" interval="18">
      <Cond type="KillEncounter" target="Adept" amount="3" display="Kill 3 Adept Encounter" />
      <Reward item="Haunted Halloween Mystery Chest" amount="1" />
    </Mission>
    <Mission id="9002" bxp="1750" seasonal="true" name="The First Paths" desc="As a seasonal character complete Dungeons with difficulty 3 and above" interval="0">
      <Cond type="CompleteDifficulty" min="3000" max="10000" amount="2" display="Complete 2 dungeons Difficulty between 3 and 10" />
      <Reward item="Intermediate Armor Selection Chest" amount="1" />
    </Mission>
  </Season>
  <Season id="57" name="" tree="Slithering Trenches" active="Twilight of the Mad God">
    <Mission id="1003" bxp="2000" name="An Ancient Invasion" desc="Complete all of the listed Dungeons" interval="0">
      <Cond type="CompleteDungeon" target="Forbidden Jungle" amount="2" display="Complete 2x Forbidden Jungle" />
      <Cond type="CompleteDungeon" target="Sprite World" amount="2" display="Complete 2x Sprite World" />
      <Reward item="Advanced Armor Selection Chest" amount="1" />
    </Mission>
  </Season>
</Missions>
<!-- Last modified by raymond at 3:22 AM EST December 30th, 2026 -->
