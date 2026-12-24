<Objects>
  <!--@exalt Object id="Spectral Slash" type="0xaba5" from="cursedLibraryObjects" sha="ec017cda" -->
  <!--@exalt Object id="Scribe Spike" type="0xaba6" from="cursedLibraryObjects" sha="7ebe4956" -->
  <!--@exalt Object id="Scholar Spell" type="0xaba7" from="cursedLibraryObjects" sha="0d7c0fb7" -->
  <!--@exalt Object id="Cardgage Curse" type="0xaba8" from="cursedLibraryObjects" sha="5fa4f5ea" -->
  <!--@exalt Object id="Centrifuge Cyclone" type="0xabac" from="cursedLibraryObjects" sha="32f96301" -->
  <!--@exalt Object id="Corruption Bolt" type="0xabad" from="cursedLibraryObjects" sha="2c37117b" -->
  <!--@exalt Object id="Twisted Tongue" type="0xabae" from="cursedLibraryObjects" sha="b4eeb182" -->
  <!--@exalt Object id="HyPEr rEalIsTIC BLoOd" type="0xabaf" from="cursedLibraryObjects" sha="122b837f" -->
  <!--@exalt Object id="Candle Fireball" type="0xabb1" from="cursedLibraryObjects" sha="7646f2fb" -->
  <!--@exalt Object id="Corruption Spinner" type="0xabb3" from="cursedLibraryObjects" sha="36e18b81" -->
  <!--@exalt Object id="Corruption Gaze" type="0xabb4" from="cursedLibraryObjects" sha="e2aebb42" -->
  <!--@exalt Object id="Book Bash" type="0xabb9" from="cursedLibraryObjects" sha="051e0e53" -->
  <!--@exalt Object id="Student Scythe" type="0xABBA" from="cursedLibraryObjects" sha="296bc012" -->
  <!--@exalt Object id="Headless Halberd" type="0xabbb" from="cursedLibraryObjects" sha="3f631e1c" -->
  <!--@exalt Object id="Headless Harbinger" type="0xabbc" from="cursedLibraryObjects" sha="d1e98691" -->
  <!--@exalt Object id="Corruption Stab" type="0xabbd" from="cursedLibraryObjects" sha="35b2526f" -->
  <!--@exalt Object id="Sharpened Fingernail" type="0xabc5" from="cursedLibraryObjects" sha="4b54be8f" -->
  <!--@exalt Object id="Finger Gun" type="0xabc6" from="cursedLibraryObjects" sha="2af823b9" -->
  <!--@exalt Object id="Cursed Library Portal" type="0xab56" from="cursedLibraryObjects" sha="6771190b" -->
  <!--@exalt Object id="Library Beholder" type="0xab61" from="cursedLibraryObjects" sha="785154fd" -->
  <!--@exalt Object id="Library Deholder" type="0xab7f" from="cursedLibraryObjects" sha="ee7dea5e" -->
  <!--@exalt Object id="HLibrary Deholder" type="0x7310" from="cursedLibraryObjects" sha="99970a6f" -->
  <!--@exalt Object id="Library Eye of the Edified" type="0xab80" from="cursedLibraryObjects" sha="b5fa6ae3" -->
  <!--@exalt Object id="Library Lips of the Lost" type="0xab67" from="cursedLibraryObjects" sha="98ecc011" -->
  <!--@exalt Object id="Library Hand of the Helpless" type="0xab82" from="cursedLibraryObjects" sha="6ac51300" -->
  <!--@exalt Object id="Library Maggot" type="0xab64" from="cursedLibraryObjects" sha="8305d218" -->
  <!--@exalt Object id="Library Poltergeist" type="0xab63" from="cursedLibraryObjects" sha="ae077837" -->
  <!--@exalt Object id="Library Soulless Scribe" type="0xab66" from="cursedLibraryObjects" sha="0debd139" -->
  <!--@exalt Object id="Library Soulless Scholar" type="0xab83" from="cursedLibraryObjects" sha="1ed67295" -->
  <!--@exalt Object id="Library Soulless Student" type="0xab84" from="cursedLibraryObjects" sha="0f529185" -->
  <!--@exalt Object id="Library Soulless Trio" type="0xab98" from="cursedLibraryObjects" sha="b12a7153" -->
  <!--@exalt Object id="Library Bookwyrm" type="0xab65" from="cursedLibraryObjects" sha="182ee586" -->
  <!--@exalt Object id="Library Headless Specter" type="0xab81" from="cursedLibraryObjects" sha="a90de31a" -->
  <!--@exalt Object id="Library Book Bomb" type="0xaba9" from="cursedLibraryObjects" sha="1fba5fa7" -->
  <!--@exalt Object id="Library Avalon Candle Helper" type="0xabc7" from="cursedLibraryObjects" sha="227c6842" -->
  <Object type="0xab93" id="Library Avalon the Archivist">
      <DisplayId>Avalon the Archivist</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>cursedLibraryCharsAvalon16x16</File>
        <Index>0</Index>
      </AnimatedTexture>
      <MaxHitPoints>22500</MaxHitPoints>
      <Defense>20</Defense>
      <Exp>6000</Exp>
      <BXP>30000</BXP>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>130</Size>
      <HitSound>monster/lizard_god_hit</HitSound>
      <DeathSound>monster/lizard_god_death</DeathSound>
      <Quest />
      <God />
      <StasisImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <StunImmune />
      <DazedImmune />
      <DontFaceAttacks />
      <EventChestBoss />
      <TrackLoot />
      <Projectile id="1">
        <ObjectId>Literature Wave</ObjectId>
        <Damage>140</Damage>
        <Speed>60</Speed>
        <Size>130</Size>
        <LifetimeMS>5500</LifetimeMS>
        <ConditionEffect duration="3">Stunned</ConditionEffect>
        <MultiHit />
        <ArmorPiercing />
      </Projectile>
      <Projectile id="2">
        <ObjectId>Candle Fireball</ObjectId>
        <Damage>100</Damage>
        <Speed>62</Speed>
        <Size>90</Size>
        <LifetimeMS>1000</LifetimeMS>
        <ConditionEffect duration="4">Stunned</ConditionEffect>
        <MultiHit />
        <Boomerang />
      </Projectile>
      <Projectile id="3">
        <ObjectId>Candle Fireball</ObjectId>
        <Damage>100</Damage>
        <Speed>67</Speed>
        <Size>90</Size>
        <LifetimeMS>1000</LifetimeMS>
        <ConditionEffect duration="4">Stunned</ConditionEffect>
        <MultiHit />
        <Boomerang />
      </Projectile>
      <Projectile id="4">
        <ObjectId>Candle Fireball</ObjectId>
        <Damage>100</Damage>
        <Speed>85</Speed>
        <Size>90</Size>
        <LifetimeMS>1000</LifetimeMS>
        <ConditionEffect duration="4">Stunned</ConditionEffect>
        <MultiHit />
        <Boomerang />
      </Projectile>
      <SoulboundDust prob="1" dustMin="37" dustMax="43" seasonalBonus="0.15">greenDust</SoulboundDust>
      <HealthBarBoss radius="30" />
      <KillStat stat="HumanoidKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENEMY,BOSS,BOSSFIGHT,QUEST,STASISIMMUNE,TRACKLOOT,HUMANOID,GOD,HPSCALEONENTRY,AMULET_ADEPT</Labels>
      <SpecialSpawn category="Bis">Cursed Library Portal</SpecialSpawn>
      <SpecialSpawn category="Chef">Great Taco</SpecialSpawn>
      <SpecialSpawn category="PetCollector">Uncommon Spooky Egg</SpecialSpawn>
      <SpecialSpawn category="Generous">Quest Chest Item</SpecialSpawn>
      <SpecialSpawn category="NobleBoss">Court of Oryx Portal</SpecialSpawn>
      <SpecialSpawn category="Dimitus">Dimitus</SpecialSpawn>
      <SpecialSpawn category="Prismimic">Prismimic Summoner</SpecialSpawn>
      <SpecialSpawn category="MysteryStatPotion">Mystery Stat Pot</SpecialSpawn>
      <SpecialSpawn category="Colorful">Mystery Dye (Clothing)</SpecialSpawn>
      <SpecialSpawn category="ExaltedBanner">ExaltationBanner</SpecialSpawn>
      <SpecialSpawn category="AgentOfOryx_Armor">Agents of Oryx Shard x1</SpecialSpawn>
      <SpecialSpawn category="Souvenir_MID">Corruption Cutter</SpecialSpawn>
      <SpecialSpawn category="Wanderer_Boss">Wander Portal Easy</SpecialSpawn>
      <SpecialSpawn category="Key_Fairy" perPlayer="true">Key Fairy Easy</SpecialSpawn>
      <SpecialSpawn category="SkinHunter" perPlayer="true">Cultured Bookwyrm Pet Stone</SpecialSpawn>
      <SpecialSpawn category="SHADOW_OF_THE_LEGION">NMR Portal Spawner 1</SpecialSpawn>
      <SpecialSpawn category="Alien_Portals">Alien Portal Randomizer</SpecialSpawn>
      <SpecialSpawn category="Mercenary_B">Mercenary B Dungeon</SpecialSpawn>
    </Object>
  <!--@exalt Object id="Library Corruption Phantom" type="0xab94" from="cursedLibraryObjects" sha="b1ff29ff" -->
  <!--@exalt Object id="Library Corruption Phantom Wisp Charger" type="0xab9a" from="cursedLibraryObjects" sha="a5de88fc" -->
  <!--@exalt Object id="Library Corruption Phantom Wisp Stalker" type="0xab9b" from="cursedLibraryObjects" sha="d9200301" -->
  <!--@exalt Object id="Library Corruption Phantom Wisp Watcher" type="0xab9c" from="cursedLibraryObjects" sha="eb5f271f" -->
  <!--@exalt Object id="Library Corruption Phantom Wisp Ravager" type="0xab9d" from="cursedLibraryObjects" sha="a13fcabc" -->
  <!--@exalt Object id="Library RealmEye Corrupt" type="0xab95" from="cursedLibraryObjects" sha="4cb16d65" -->
  <!--@exalt Object id="Library RealmEye" type="0xab96" from="cursedLibraryObjects" sha="ba41a09a" -->
  <!--@exalt Object id="Library Switch Corrupted" type="0xab9e" from="cursedLibraryObjects" sha="75b6e14f" -->
  <!--@exalt Object id="Library Corruption Trigger" type="0xab9f" from="cursedLibraryObjects" sha="3e33aa24" -->
  <!--@exalt Object id="Library Switch Revealer" type="0xabb6" from="cursedLibraryObjects" sha="b4c9d1e5" -->
  <!--@exalt Object id="Library Switch" type="0xab60" from="cursedLibraryObjects" sha="8f21440b" -->
  <!--@exalt Object id="Library Bookshelf Anchor Vertical Start Up" type="0xab86" from="cursedLibraryObjects" sha="ef0ad5b0" -->
  <!--@exalt Object id="Library Bookshelf Anchor Vertical Start Down" type="0xab87" from="cursedLibraryObjects" sha="22c8f6d1" -->
  <!--@exalt Object id="Library Bookshelf Anchor Horizontal Start Up" type="0xab88" from="cursedLibraryObjects" sha="4096632b" -->
  <!--@exalt Object id="Library Bookshelf Anchor Horizontal Start Down" type="0xab89" from="cursedLibraryObjects" sha="43c15526" -->
  <!--@exalt Object id="Library Sky Beam" type="0xab97" from="cursedLibraryObjects" sha="0de318e8" -->
  <!--@exalt Object id="Library Purification Circle" type="0xabb8" from="cursedLibraryObjects" sha="96458218" -->
  <!--@exalt Object id="Library Torch Remover" type="0xab99" from="cursedLibraryObjects" sha="43c0994e" -->
  <!--@exalt Object id="Library Tome Toss" type="0xabc8" from="cursedLibraryObjects" sha="d6172cdf" -->
  <!--@exalt Object id="Library Tome of Knowledge" type="0xaba0" from="cursedLibraryObjects" sha="a6ec8378" -->
  <!--@exalt Object id="Library Avalon Anchor NW" type="0xab8a" from="cursedLibraryObjects" sha="3325e499" -->
  <!--@exalt Object id="Library Avalon Anchor N" type="0xab8b" from="cursedLibraryObjects" sha="7335c57c" -->
  <!--@exalt Object id="Library Avalon Anchor NE" type="0xab8c" from="cursedLibraryObjects" sha="52f8f4e3" -->
  <!--@exalt Object id="Library Avalon Anchor W" type="0xab8d" from="cursedLibraryObjects" sha="c0094cdc" -->
  <!--@exalt Object id="Library Avalon Anchor C" type="0xab8e" from="cursedLibraryObjects" sha="fb27e204" -->
  <!--@exalt Object id="Library Avalon Anchor E" type="0xab8f" from="cursedLibraryObjects" sha="8e04298f" -->
  <!--@exalt Object id="Library Avalon Anchor SW" type="0xab90" from="cursedLibraryObjects" sha="393fa00c" -->
  <!--@exalt Object id="Library Avalon Anchor S" type="0xab91" from="cursedLibraryObjects" sha="7720b2b2" -->
  <!--@exalt Object id="Library Avalon Anchor SE" type="0xab92" from="cursedLibraryObjects" sha="f6c1999d" -->
  <!--@exalt Object id="Library Corruption NW" type="0xabc9" from="cursedLibraryObjects" sha="c7bc6963" -->
  <!--@exalt Object id="Library Corruption N" type="0xabca" from="cursedLibraryObjects" sha="26b91421" -->
  <!--@exalt Object id="Library Corruption NE" type="0xabcb" from="cursedLibraryObjects" sha="e0f82f56" -->
  <!--@exalt Object id="Library Corruption W" type="0xabcc" from="cursedLibraryObjects" sha="7abd4851" -->
  <!--@exalt Object id="Library Corruption C" type="0xabcd" from="cursedLibraryObjects" sha="30191d21" -->
  <!--@exalt Object id="Library Corruption E" type="0xabce" from="cursedLibraryObjects" sha="d9f6dd79" -->
  <!--@exalt Object id="Library Corruption SW" type="0xabcf" from="cursedLibraryObjects" sha="8ddc9a38" -->
  <!--@exalt Object id="Library Corruption S" type="0xabd0" from="cursedLibraryObjects" sha="8ab691a2" -->
  <!--@exalt Object id="Library Corruption SE" type="0xabd1" from="cursedLibraryObjects" sha="196b39c0" -->
  <!--@exalt Object id="Library Stone Wall" type="0xab58" from="cursedLibraryObjects" sha="8cb1115f" -->
  <!--@exalt Object id="Library Flame Wall" type="0xab59" from="cursedLibraryObjects" sha="a44f9185" -->
  <!--@exalt Object id="Library Corrupt Flame Wall" type="0xabb7" from="cursedLibraryObjects" sha="14201651" -->
  <!--@exalt Object id="Library Bookshelf" type="0xab5a" from="cursedLibraryObjects" sha="f385aefb" -->
  <!--@exalt Object id="Library Bookshelf Empty" type="0xab5b" from="cursedLibraryObjects" sha="c191d593" -->
  <!--@exalt Object id="Library Bookshelf Empty Destructible" type="0xabbe" from="cursedLibraryObjects" sha="0dadeca8" -->
  <!--@exalt Object id="Library Secret Wall" type="0xab5f" from="cursedLibraryObjects" sha="a966527f" -->
  <!--@exalt Object id="Library Bookshelf Empty Warning" type="0xab85" from="cursedLibraryObjects" sha="04cbcb4e" -->
  <!--@exalt Object id="Library Decor Pillar" type="0xab5c" from="cursedLibraryObjects" sha="b0826028" -->
  <!--@exalt Object id="Library Stone Pillar" type="0xab5d" from="cursedLibraryObjects" sha="0a77695f" -->
  <!--@exalt Object id="Library Bookshelf Pillar" type="0xab5e" from="cursedLibraryObjects" sha="f502ec55" -->
  <!--@exalt Object id="Library Table Outer" type="0xab68" from="cursedLibraryObjects" sha="4c9ec792" -->
  <!--@exalt Object id="Library Table Outer UL" type="0xab69" from="cursedLibraryObjects" sha="2cc8d87d" -->
  <!--@exalt Object id="Library Table Outer UR" type="0xab6a" from="cursedLibraryObjects" sha="fa71a40b" -->
  <!--@exalt Object id="Library Table Outer LR" type="0xab6b" from="cursedLibraryObjects" sha="1c122757" -->
  <!--@exalt Object id="Library Table Outer LL" type="0xab6c" from="cursedLibraryObjects" sha="9a7d71a3" -->
  <!--@exalt Object id="Library Table Inner" type="0xab6d" from="cursedLibraryObjects" sha="f3ff0a8a" -->
  <!--@exalt Object id="Library Table Inner Paper" type="0xab6e" from="cursedLibraryObjects" sha="e2314bf0" -->
  <!--@exalt Object id="Library Table Inner Paper Stack" type="0xab6f" from="cursedLibraryObjects" sha="52bfa2b9" -->
  <!--@exalt Object id="Library Table Inner Object" type="0xab70" from="cursedLibraryObjects" sha="6ac6c0aa" -->
  <!--@exalt Object id="Library Table Outer Object" type="0xabbf" from="cursedLibraryObjects" sha="e3c07189" -->
  <!--@exalt Object id="Library Small Book Hover" type="0xab71" from="cursedLibraryObjects" sha="0ddf7995" -->
  <!--@exalt Object id="Library Big Book Hover" type="0xab72" from="cursedLibraryObjects" sha="fb8d2a37" -->
  <!--@exalt Object id="Library Open Book Hover" type="0xab73" from="cursedLibraryObjects" sha="631fd821" -->
  <!--@exalt Object id="Library Book Stack Hover" type="0xab74" from="cursedLibraryObjects" sha="3edbf026" -->
  <!--@exalt Object id="Library Candle Small Hover" type="0xab75" from="cursedLibraryObjects" sha="5066a417" -->
  <!--@exalt Object id="Library Candle Medium Hover" type="0xab76" from="cursedLibraryObjects" sha="d2f6970d" -->
  <!--@exalt Object id="Library Candle Big Hover" type="0xab77" from="cursedLibraryObjects" sha="0e1a407b" -->
  <!--@exalt Object id="Library Small Book" type="0xab78" from="cursedLibraryObjects" sha="6760cee4" -->
  <!--@exalt Object id="Library Big Book" type="0xab79" from="cursedLibraryObjects" sha="9dd3ed91" -->
  <!--@exalt Object id="Library Open Book" type="0xab7a" from="cursedLibraryObjects" sha="b1030d20" -->
  <!--@exalt Object id="Library Book Stack" type="0xab7b" from="cursedLibraryObjects" sha="d7857997" -->
  <!--@exalt Object id="Library Candle Small" type="0xab7c" from="cursedLibraryObjects" sha="df2556ae" -->
  <!--@exalt Object id="Library Candle Medium" type="0xab7d" from="cursedLibraryObjects" sha="076b6551" -->
  <!--@exalt Object id="Library Candle Big" type="0xab7e" from="cursedLibraryObjects" sha="58a8eba2" -->
</Objects>
<!-- Last modified by raymond at 7:52 PM EST December 23rd, 2026 -->
