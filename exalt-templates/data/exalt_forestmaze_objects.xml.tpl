<Objects>
  <Object type="0x5e62" id="Mama Megamoth">
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>exaltChars16x16rEncounters</File>
        <Index>106</Index>
      </AnimatedTexture>
      <HitSound>monster/bats_hit</HitSound>
      <DeathSound>monster/bats_death</DeathSound>
      <MaxHitPoints>750</MaxHitPoints>
      <Defense>5</Defense>
      <Exp>300</Exp>
      <BXP>1425</BXP>
      <Size>140</Size>
      <Flying />
      <Z>0.2</Z>
      <God />
      <Quest />
      <EventChestBoss />
      <TrackLoot />
      <Projectile id="0">
        <ObjectId>Moth Dust</ObjectId>
        <Damage>25</Damage>
        <Speed>5</Speed>
        <LifetimeMS>2000</LifetimeMS>
        <Size>90</Size>
        <ConditionEffect duration="3">Stunned</ConditionEffect>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Moth Dust</ObjectId>
        <Speed>130</Speed>
        <Damage>1</Damage>
        <Size>100</Size>
        <LifetimeMS>2000</LifetimeMS>
        <ConditionEffect duration="3">Stunned</ConditionEffect>
        <MultiHit />
      </Projectile>
      <Projectile id="2">
        <ObjectId>Small Moth Bullet</ObjectId>
        <Speed>65</Speed>
        <Damage>15</Damage>
        <Size>100</Size>
        <LifetimeMS>3000</LifetimeMS>
        <ConditionEffect duration="1.4">Unstable</ConditionEffect>
        <MultiHit />
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="1" dustMax="3" seasonalBonus="0.15">greenDust</SoulboundDust>
      <HealthBarBoss radius="20" />
      <KillStat stat="BeastKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENEMY,BOSS,BOSSFIGHT,QUEST,TRACKLOOT,BEAST,GOD,HPSCALEONENTRY,AMULET_ROOKIE</Labels>
      <SpecialSpawn category="Bis">Forest Maze Portal</SpecialSpawn>
      <SpecialSpawn category="Chef">Soft Drink</SpecialSpawn>
      <SpecialSpawn category="PetCollector">Common Woodland Egg</SpecialSpawn>
      <SpecialSpawn category="Generous">Beginner Quest Chest Item</SpecialSpawn>
      <SpecialSpawn category="NobleBoss">Court of Oryx Portal</SpecialSpawn>
      <SpecialSpawn category="Dimitus">Dimitus Easy</SpecialSpawn>
      <SpecialSpawn category="Prismimic">Prismimic Summoner</SpecialSpawn>
      <SpecialSpawn category="MysteryStatPotion">Mystery Stat Pot</SpecialSpawn>
      <SpecialSpawn category="Colorful">Mystery Dye (Accessory)</SpecialSpawn>
      <SpecialSpawn category="ExaltedBanner">ExaltationBanner</SpecialSpawn>
      <SpecialSpawn category="AgentOfOryx_Ring">Agents of Oryx Shard x1</SpecialSpawn>
      <SpecialSpawn category="Souvenir_LOW">Bramble Bow</SpecialSpawn>
      <SpecialSpawn category="Wanderer_Boss">Wander Portal Ultra Easy</SpecialSpawn>
      <SpecialSpawn category="SkinHunter" perPlayer="true">Sapling Buddy Pet Stone</SpecialSpawn>
      <SpecialSpawn category="Key_Fairy" perPlayer="true">Key Fairy Easy</SpecialSpawn>
      <SpecialSpawn category="Easter_Loot">Loot Bunny</SpecialSpawn>
      <SpecialSpawn category="Alien_Portals">Alien Portal Randomizer</SpecialSpawn>
      <SpecialSpawn category="SHADOW_OF_THE_LEGION">NMR Portal Spawner 1</SpecialSpawn>
    </Object>
  <!--@exalt Object id="Mini Megamoth" type="0x5e61" from="forestMaze" sha="2d136008" -->
  <!--@exalt Object id="Armored Squirrel" type="0x5e60" from="forestMaze" sha="482f24e7" -->
  <!--@exalt Object id="Ultimate Squirrel" type="0x5e63" from="forestMaze" sha="d047acc2" -->
  <!--@exalt Object id="Forest Goblin Mage" type="0x5e4d" from="forestMaze" sha="3b356085" -->
  <!--@exalt Object id="Forest Goblin" type="0x5e4c" from="forestMaze" sha="3b035244" -->
  <!--@exalt Object id="Forrest Shady Floor" type="0x5e5f" from="forestMaze" sha="620f276d" -->
  <!--@exalt Object id="Forrest Shady Corner DL" type="0x5e5e" from="forestMaze" sha="8a6b3822" -->
  <!--@exalt Object id="Forrest Shady Corner DR" type="0x5e5d" from="forestMaze" sha="b6af6bc5" -->
  <!--@exalt Object id="Forrest Shady Corner UL" type="0x5e5c" from="forestMaze" sha="447569e1" -->
  <!--@exalt Object id="Forrest Shady Corner UR" type="0x5e5b" from="forestMaze" sha="889bc470" -->
  <!--@exalt Object id="Forrest Shady OCorner DL" type="0x5e5a" from="forestMaze" sha="c3a53328" -->
  <!--@exalt Object id="Forrest Shady OCorner DR" type="0x5e59" from="forestMaze" sha="521afb24" -->
  <!--@exalt Object id="Forrest Shady OCorner UL" type="0x5e58" from="forestMaze" sha="f573253c" -->
  <!--@exalt Object id="Forrest Shady OCorner UR" type="0x5e57" from="forestMaze" sha="be320a89" -->
  <!--@exalt Object id="Forrest Shady Edge UP" type="0x5e56" from="forestMaze" sha="7fd9b121" -->
  <!--@exalt Object id="Forrest Shady Edge DN" type="0x5e55" from="forestMaze" sha="9240674b" -->
  <!--@exalt Object id="Forrest Shady Edge LF" type="0x5e54" from="forestMaze" sha="9a5bfe3e" -->
  <!--@exalt Object id="Forrest Shady Edge RT" type="0x5e53" from="forestMaze" sha="23dd4944" -->
  <!--@exalt Object id="Forrest Shady Floor DR" type="0x5e52" from="forestMaze" sha="f47e4f19" -->
  <!--@exalt Object id="Forrest Shady Floor DL" type="0x5e51" from="forestMaze" sha="630811be" -->
  <!--@exalt Object id="Forrest Shady Floor UR" type="0x5e50" from="forestMaze" sha="6ae793de" -->
  <!--@exalt Object id="Forrest Shady Floor UL" type="0x5e4f" from="forestMaze" sha="d94d1557" -->
</Objects>
<!-- Last modified by raymond at 7:11 PM EST December 10th, 2026 -->
