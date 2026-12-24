<Objects>
  <Object type="0x7461" id="Puppet Master v2">
      <DisplayId>The Puppet Master</DisplayId>
      <Class>Character</Class>
      <Group>Master</Group>
      <Enemy />
      <AnimatedTexture>
        <File>d3Chars16x16rEmbed</File>
        <Index>0x02</Index>
      </AnimatedTexture>
      <AltTexture id="1">
        <AnimatedTexture>
          <File>d3Chars16x16rEmbed</File>
          <Index>0x01</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="2">
        <AnimatedTexture>
          <File>d3Chars16x16rEmbed</File>
          <Index>0x03</Index>
        </AnimatedTexture>
      </AltTexture>
      <MinimapIcon piece="Boss" />
      <HitSound>monster/skeletons_hit</HitSound>
      <DeathSound>monster/skeletons_death</DeathSound>
      <Size>140</Size>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <ShadowSize>90</ShadowSize>
      <MaxHitPoints>67500</MaxHitPoints>
      <Defense>40</Defense>
      <Exp>35000</Exp>
      <BXP>175000</BXP>
      <Level>20</Level>
      <Quest />
      <StasisImmune />
      <StunImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <EventChestBoss />
      <TrackLoot />
      <AlwaysPositiveHealth />
      <Projectile id="0">
        <ObjectId>Jester Bolt</ObjectId>
        <Speed>30</Speed>
        <Damage>150</Damage>
        <LifetimeMS>5000</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>Puppet Green Wheel</ObjectId>
        <Speed>85</Speed>
        <Damage>70</Damage>
        <Size>100</Size>
        <LifetimeMS>1800</LifetimeMS>
        <ConditionEffect duration="5" target="1">Stasis</ConditionEffect>
        <MultiHit />
      </Projectile>
      <Projectile id="2">
        <ObjectId>Jester Bolt</ObjectId>
        <Speed>60</Speed>
        <Damage>80</Damage>
        <LifetimeMS>3000</LifetimeMS>
        <Size>100</Size>
      </Projectile>
      <Projectile id="3">
        <ObjectId>Puppet Green Wheel</ObjectId>
        <Speed>35</Speed>
        <Damage>55</Damage>
        <LifetimeMS>7000</LifetimeMS>
        <Size>80</Size>
        <ConditionEffect duration="7" target="1">Stasis</ConditionEffect>
        <MultiHit />
      </Projectile>
      <Projectile id="4">
        <ObjectId>Jester Bolt</ObjectId>
        <Speed>50</Speed>
        <Damage>150</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>140</Size>
        <MultiHit />
      </Projectile>
      <SoulboundDust dustMin="27" dustMax="35" seasonalBonus="0.15">greenDust</SoulboundDust>
      <SoulboundDust dustMin="35" dustMax="43" seasonalBonus="0.15">redDust</SoulboundDust>
      <HealthBarBoss radius="40" />
      <KillStat stat="GrotesqueKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENEMY,BOSS,BOSSFIGHT,QUEST,STASISIMMUNE,TRACKLOOT,GROTESQUE,GOD,STGEMDROP,HPSCALEONENTRY,AMULET_ADEPT</Labels>
      <SpecialSpawn category="Bis">Puppet Encore Portal</SpecialSpawn>
      <SpecialSpawn category="Chef">Great Taco</SpecialSpawn>
      <SpecialSpawn category="PetCollector">Uncommon ???? Egg</SpecialSpawn>
      <SpecialSpawn category="Generous">Epic Quest Chest Item</SpecialSpawn>
      <SpecialSpawn category="NobleBoss">Court of Oryx Portal</SpecialSpawn>
      <SpecialSpawn category="Dimitus">Dimitus</SpecialSpawn>
      <SpecialSpawn category="Prismimic">Prismimic Summoner</SpecialSpawn>
      <SpecialSpawn category="MysteryStatPotion">Mystery Stat Pot</SpecialSpawn>
      <SpecialSpawn category="Colorful">Mystery Dye (Clothing)</SpecialSpawn>
      <SpecialSpawn category="ExaltedBanner">ExaltationBanner</SpecialSpawn>
      <SpecialSpawn category="AgentOfOryx_Weapon">Agents of Oryx Shard x1</SpecialSpawn>
      <SpecialSpawn category="AgentOfOryx_Ring">Agents of Oryx Shard x1</SpecialSpawn>
      <SpecialSpawn category="Souvenir_HIG">Thousand Shot</SpecialSpawn>
      <SpecialSpawn category="Wanderer_Boss">Wander Portal Mid</SpecialSpawn>
      <SpecialSpawn category="SkinHunter" perPlayer="true">Jaco Pet Stone</SpecialSpawn>
      <SpecialSpawn category="Key_Fairy" perPlayer="true">Key Fairy Mid</SpecialSpawn>
      <SpecialSpawn category="Token">3STToken</SpecialSpawn>
      <SpecialSpawn category="Oryxmania">Puppet Arena Portal</SpecialSpawn>
      <SpecialSpawn category="Easter_Loot">Loot Bunny</SpecialSpawn>
      <SpecialSpawn category="Alien_Portals">Alien Portal Randomizer</SpecialSpawn>
      <SpecialSpawn category="SHADOW_OF_THE_LEGION">NMR Portal Spawner 1</SpecialSpawn>
      <SpecialSpawn category="Mercenary_C">Mercenary C Dungeon</SpecialSpawn>
      <Presentation>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="HomingFire" type="0x74a1" from="puppetMasterEncore" sha="583ea4ab" -->
  <!--@exalt Object id="Encore Huntress Statue" type="0x74a3" from="puppetMasterEncore" sha="ad5775cb" -->
  <!--@exalt Object id="Encore Huntress" type="0x7464" from="puppetMasterEncore" sha="b9dff8f2" -->
  <!--@exalt Object id="Huntress Trap" type="0x7465" from="puppetMasterEncore" sha="1b611a5d" -->
  <!--@exalt Object id="Encore Trickster Statue" type="0x74a4" from="puppetMasterEncore" sha="6bc16b10" -->
  <!--@exalt Object id="Encore Trickster" type="0x746e" from="puppetMasterEncore" sha="829ba485" -->
  <!--@exalt Object id="Puppet Clone" type="0x748a" from="puppetMasterEncore" sha="94ae830e" -->
  <!--@exalt Object id="Confuse Puppet Statue" type="0x74a5" from="puppetMasterEncore" sha="e8195474" -->
  <!--@exalt Object id="Confuse Puppet" type="0x7474" from="puppetMasterEncore" sha="7cba14ec" -->
  <!--@exalt Object id="Bleed Puppet Statue" type="0x74a6" from="puppetMasterEncore" sha="c9343dc8" -->
  <!--@exalt Object id="Bleed Puppet" type="0x7489" from="puppetMasterEncore" sha="059b8ec1" -->
</Objects>
<!-- Last modified by raymond at 7:52 PM EST December 23rd, 2026 -->
