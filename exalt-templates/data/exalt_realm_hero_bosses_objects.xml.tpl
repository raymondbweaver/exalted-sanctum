<Objects>
  <!--@exalt Object id="New Scout Colony" type="0xCDFF" from="heroes" sha="c43e3e5e" -->
  <!--@exalt Object id="Maiden of the Sea" type="0x86cc" from="heroes" sha="c1691880" -->
  <!--@exalt Object id="Celestial Sprite" type="0xAC77" from="heroes" sha="cd67315a" -->
  <!--@exalt Object id="Celestial Sprite Twirl" type="0xAC7F" from="heroes" sha="02cbd682" -->
  <!--@exalt Object id="Celestial Sprite Bolt" type="0xAC81" from="heroes" sha="141ea826" -->
  <Object id="Artificial Sprite God" type="0x870a">
      <DisplayId>Artificial Sprite God</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>68</Index>
      </AnimatedTexture>
      <Color>0xD50065</Color>
      <MinimapIcon piece="Miniboss" />
      <HitSound>monster/cubes_hit</HitSound>
      <DeathSound>monster/cubes_death</DeathSound>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>125</Size>
      <MaxHitPoints>18500</MaxHitPoints>
      <Defense>20</Defense>
      <Quest />
      <Hero />
      <StasisImmune />
      <AlwaysPositiveHealth />
      <Level>20</Level>
      <Exp>2500</Exp>
      <BXP>12500</BXP>
      <RealmScore biome="SpriteForest">500</RealmScore>
      <TrackLoot />
      <Projectile id="0">
        <ObjectId>InvisibleLaser</ObjectId>
        <Laser>10</Laser>
        <Damage>0</Damage>
        <Speed>0</Speed>
        <LifetimeMS>400</LifetimeMS>
        <Size>15</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>InvisibleLaser</ObjectId>
        <Laser>10</Laser>
        <Damage>50</Damage>
        <Speed>0</Speed>
        <LifetimeMS>400</LifetimeMS>
        <Size>50</Size>
        <ArmorPiercing />
        <MultiHit />
      </Projectile>
      <Projectile id="2">
        <ObjectId>Blue Sprite Beam</ObjectId>
        <Damage>90</Damage>
        <Speed>20</Speed>
        <Size>90</Size>
        <Acceleration>25</Acceleration>
        <AccelerationDelay>400</AccelerationDelay>
        <SpeedClamp>70</SpeedClamp>
        <LifetimeMS>2500</LifetimeMS>
        <ConditionEffect duration="1">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="3">
        <ObjectId>Rainbow Sprite Star</ObjectId>
        <Damage>40</Damage>
        <Speed>45</Speed>
        <Size>110</Size>
        <Boomerang />
        <ArmorPiercing />
        <LifetimeMS>4400</LifetimeMS>
        <ConditionEffect duration="1">Exposed</ConditionEffect>
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
    </Object>
  <!--@exalt Object id="Artificial Sprite Satellite" type="0x870b" from="heroes" sha="078b77ff" -->
  <!--@exalt Object id="Artificial Sprite Child" type="0x870c" from="heroes" sha="d6fe3129" -->
  <!--@exalt Object id="Artificial Sprite God Target" type="0x870f" from="heroes" sha="d129892e" -->
  <!--@exalt Object id="Alluring Blossom" type="0x4267" from="heroes" sha="4e90df5b" -->
  <!--@exalt Object id="Alluring Blossom Minion Pink" type="0x4268" from="heroes" sha="6c468f4d" -->
  <!--@exalt Object id="Alluring Blossom Minion Purple" type="0x4269" from="heroes" sha="0fe67943" -->
  <!--@exalt Object id="Alluring Blossom Minion Blue" type="0x426a" from="heroes" sha="091db9e7" -->
  <!--@exalt Object id="Alluring Blossom Minion Red" type="0x5dcb" from="heroes" sha="81288965" -->
  <!--@exalt Object id="Hornet's Nest" type="0x872b" from="heroes" sha="0b1d3c67" -->
  <!--@exalt Object id="Angry Hornet" type="0x872c" from="heroes" sha="8a53baea" -->
  <!--@exalt Object id="Elder Ent Ancient Inactive" type="0x5644" from="heroes" sha="84101b3f" -->
  <!--@exalt Object id="Elder Ent Ancient" type="0xc76f" from="heroes" sha="b21d6c75" -->
  <!--@exalt Object id="Elder Ent Ancient Explosion 1" type="0xc770" from="heroes" sha="591d0da4" -->
  <!--@exalt Object id="Elder Ent Ancient Explosion 2" type="0xc772" from="heroes" sha="d312d6f4" -->
  <!--@exalt Object id="Elder Ent" type="0xc771" from="heroes" sha="ed0497fe" -->
  <Object id="Organ Harvester" type="0x86cd">
      <DisplayId>Organ Harvester</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>71</Index>
      </AnimatedTexture>
      <Color>0xD50065</Color>
      <MinimapIcon piece="Miniboss" />
      <HitSound>monster/pirates_hit</HitSound>
      <DeathSound>monster/pirates_death</DeathSound>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>140</Size>
      <MaxHitPoints>31000</MaxHitPoints>
      <Defense>40</Defense>
      <Quest />
      <StasisImmune />
      <StunImmune />
      <PetrifyImmune />
      <Exp>6000</Exp>
      <BXP>30000</BXP>
      <RealmScore biome="SanguineForest">750</RealmScore>
      <TrackLoot />
      <Level>20</Level>
      <Projectile id="0">
        <ObjectId>AoO Spell Proj</ObjectId>
        <Speed>90</Speed>
        <Damage>150</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>140</Size>
        <MultiHit />
        <Boomerang />
        <PassesCover />
        <ConditionEffect duration="1.5">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Black Flail Chain</ObjectId>
        <Speed>75</Speed>
        <Damage>50</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>110</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <PassesCover />
        <ConditionEffect duration="1">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Black Flail Chain</ObjectId>
        <Speed>60</Speed>
        <Damage>50</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>110</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <PassesCover />
        <ConditionEffect duration="1">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="3">
        <ObjectId>Black Flail Chain</ObjectId>
        <Speed>45</Speed>
        <Damage>50</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>110</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <PassesCover />
        <ConditionEffect duration="1">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="4">
        <ObjectId>Black Flail Chain</ObjectId>
        <Speed>30</Speed>
        <Damage>50</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>110</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <PassesCover />
        <ConditionEffect duration="1">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="5">
        <ObjectId>Black Flail Chain</ObjectId>
        <Speed>15</Speed>
        <Damage>50</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>110</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <PassesCover />
        <ConditionEffect duration="1">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="6">
        <ObjectId>MV Warning Projectile</ObjectId>
        <Speed>85</Speed>
        <Damage>0</Damage>
        <LifetimeMS>1200</LifetimeMS>
        <Size>150</Size>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="7">
        <ObjectId>Bonegrind Cleaver</ObjectId>
        <Speed>50</Speed>
        <Damage>60</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>140</Size>
        <ConditionEffect duration="5">Bleeding</ConditionEffect>
      </Projectile>
      <Projectile id="8">
        <ObjectId>Obsidian Vortex</ObjectId>
        <Speed>70</Speed>
        <Damage>80</Damage>
        <LifetimeMS>2200</LifetimeMS>
        <Size>120</Size>
        <ArmorPiercing />
        <MultiHit />
        <ConditionEffect duration="3">Armor Broken</ConditionEffect>
      </Projectile>
      <Projectile id="9">
        <ObjectId>SulfW Black Thorn</ObjectId>
        <Speed>70</Speed>
        <Damage>120</Damage>
        <LifetimeMS>2500</LifetimeMS>
        <Size>110</Size>
        <Acceleration>-30</Acceleration>
        <AccelerationDelay>0</AccelerationDelay>
        <SpeedClamp>10</SpeedClamp>
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">redDust</SoulboundDust>
    </Object>
  <!--@exalt Object id="AI Alien Neo Tubes" type="0xdbee" from="alienInvasionObjects" sha="e43b5a8d" -->
  <Object type="0xa235" id="Bonegrind Cleaver">
      <Class>Projectile</Class>
      <Texture>
        <File>lofiProjs</File>
        <Index>0x7c</Index>
      </Texture>
      <Rotation>100</Rotation>
    </Object>
  <!--@exalt Object id="EH Queen Yellow Stinger Large" type="0x1ab5" from="projectiles" sha="c0f339fe" -->
  <!--@exalt Object id="Red Star New" type="0x5c20" from="projectiles" sha="d93385cc" -->
  <!--@exalt Object id="BellaBerry New" type="0x5c22" from="projectiles" sha="dda410b2" -->
  <!--@exalt Object id="BellaLeaf New" type="0x5c24" from="projectiles" sha="bccf27ac" -->
  <!--@exalt Object id="MV Petal Spike" type="0x502c" from="moonlightVillageObjects" sha="ef5b7062" -->
  <!--@exalt Object id="MV Flower Bolt" type="0x502e" from="moonlightVillageObjects" sha="7ea603dd" -->
</Objects>
<!-- Last modified by raymond at 7:11 PM EST December 10th, 2026 -->
