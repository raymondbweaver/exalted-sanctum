<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <!--@exalt Object id="Jotunn" type="0xA583" from="newEventChestObjects" sha="aff20315" -->
  <Object id="Jotunn Shockwave" type="0x9ba0">
    <DisplayId>Jotunn</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>exaltChars8x8rEncounters</File>
      <Index>10</Index>
    </AnimatedTexture>
    <Invincible />
    <Projectile id="0">
      <ObjectId>Frosted Troll Proj</ObjectId>
      <Speed>60</Speed>
      <SpeedClamp>120</SpeedClamp>
      <Acceleration>200</Acceleration>
      <AccelerationDelay>500</AccelerationDelay>
      <Damage>100</Damage>
      <Size>150</Size>
      <CollisionMult>1.2</CollisionMult>
      <LifetimeMS>3000</LifetimeMS>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Frosted Troll Shot</ObjectId>
      <Speed>60</Speed>
      <Damage>40</Damage>
      <CurrentHealthDamage>0.075</CurrentHealthDamage>
      <Size>120</Size>
      <LifetimeMS>2500</LifetimeMS>
    </Projectile>
    <Projectile id="2">
      <ObjectId>Frosted Ogre Spike</ObjectId>
      <Speed>50</Speed>
      <SpeedClamp>100</SpeedClamp>
      <AccelerationDelay>600</AccelerationDelay>
      <Acceleration>200</Acceleration>
      <Damage>80</Damage>
      <Size>150</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
      <MultiHit />
    </Projectile>
    <Size>1</Size>
    <Block noneExist="Jotunn" />
  </Object>
  <!--@exalt Object id="Frosted Soul" type="0x9ba1" from="newEventChestObjects" sha="d86b9154" -->
  <!--@exalt Object id="New Frosted Howler" type="0x9b97" from="newEventChestObjects" sha="4c89446c" -->
  <!--@exalt Object id="Howler Ice" type="0x9bc5" from="newEventChestObjects" sha="6a3a1ff7" -->
  <!--@exalt Object id="Howler Ice Map" type="0x9ba4" from="newEventChestObjects" sha="5b6971cf" -->
  <!--@exalt Object id="New Frosted Ogre" type="0x9b98" from="newEventChestObjects" sha="bade8658" -->
  <!--@exalt Object id="New Frosted Troll" type="0x9b99" from="newEventChestObjects" sha="9d435133" -->
  <!--@exalt Object id="Jotunn Initiator" type="0xA587" from="newEventChestObjects" sha="fb92449a" -->
  <!--@exalt Object id="Jotunn Map Clean" type="0x8AA3" from="newEventChestObjects" sha="eb847c66" -->
  <!--@exalt Object id="Assembled Giant Spawner" type="0x5645" from="heroes" sha="fdfd366a" -->
  <!--@exalt Object id="Assembled Giant Body" type="0x86b5" from="heroes" sha="4956dd9d" -->
  <!--@exalt Object id="Assembled Giant Head" type="0x86b0" from="heroes" sha="e2081c51" -->
  <!--@exalt Object id="Assembled Giant Arm" type="0x86b6" from="heroes" sha="524a0d0f" -->
  <Object type="0x80fa" id="Oryxmas Realm Present">
    <Class>Character</Class>
    <Enemy />
    <KeepDamageRecord />
    <TrackLoot />
    <Color>0xFFFF00</Color>
    <MinimapIcon color="FFFF00" piece="Present" />
    <RandomTexture>
         ORYXMAS ORIGINAL
         <Texture>
        <File>santaWorkshopObjects16x16</File>
        <Index>0x1a</Index>
      </Texture>
      <Texture>
        <File>santaWorkshopObjects16x16</File>
        <Index>0x1b</Index>
      </Texture>
      <Texture>
        <File>santaWorkshopObjects16x16</File>
        <Index>0x1c</Index>
      </Texture>
      <Texture>
        <File>santaWorkshopObjects16x16</File>
        <Index>0x1d</Index>
      </Texture>
      <Texture>
        <File>santaWorkshopObjects16x16</File>
        <Index>0x1e</Index>
      </Texture>
    </RandomTexture>
    <MaxHitPoints>20000</MaxHitPoints>
    <Defense>0</Defense>
    <Size>100</Size>
    <Exp>1000</Exp>
    <StasisImmune />
      &gt;
      <KillStat stat="StructureKills" />
    <Labels>ENEMY,MINION,STASISIMMUNE,TRACKLOOT,MINION_STRONG</Labels>
    <SpecialSpawn category="Heroic_Orb_Strong">Heroic Orb</SpecialSpawn>
    <SpecialSpawn category="Defense_Orb">Orb of Defense</SpecialSpawn>
    <SpecialSpawn category="Frenzy_Orb">Orb of Frenzy</SpecialSpawn>
    <SpecialSpawn category="Damage_Orb">Orb of Damage</SpecialSpawn>
    <SpecialSpawn category="Range_Orb">Orb of Range</SpecialSpawn>
    <SpecialSpawn category="Speed_Orb">Orb of Speed</SpecialSpawn>
    <SpecialSpawn category="Swarm_Spider_High_Spawner">Swarm Spider High Spawner</SpecialSpawn>
    <SpecialSpawn category="Swarm_Spirit_Snake_Spawner">Swarm Spirit Snake Spawner</SpecialSpawn>
  </Object>
  <Object type="0xA57E" id="Frosted Ogre Proj">
    <Class>Projectile</Class>
    <Texture>
      <File>exaltLofiObj3</File>
      <Index>3181</Index>
    </Texture>
  </Object>
  <!--@exalt Object id="Frosted Ogre Spike" type="0x9bc6" from="newEventChestObjects" sha="333e9078" -->
  <Object type="0xA57F" id="Frosted Ogre Sting">
    <Class>Projectile</Class>
    <Texture>
      <File>exaltLofiObj3</File>
      <Index>3182</Index>
    </Texture>
    <AngleCorrection>1</AngleCorrection>
  </Object>
  <!--@exalt Object id="Jotunn Ball" type="0xA586" from="projectiles" sha="14b9d3b2" -->
</Objects>
<!-- Last modified by raymond at 3:31 PM EST December 19th, 2026 -->
