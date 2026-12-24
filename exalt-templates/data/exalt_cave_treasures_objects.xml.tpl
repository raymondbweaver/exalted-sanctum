<Objects>
  <!--@exalt Object id="Treasure Thief" type="0x1e17" from="caveOfAThousandTreasures" sha="01b0123b" -->
  <!--@exalt Object id="Treasure Dropper" type="0x1e18" from="caveOfAThousandTreasures" sha="93bf0f26" -->
  <!--@exalt Object id="Treasure Pile" type="0x1e40" from="caveOfAThousandTreasures" sha="63935b9f" -->
  <!--@exalt Object id="Treasure Chests" type="0x1e41" from="caveOfAThousandTreasures" sha="197eb9cb" -->
  <Object type="0x1e42" id="Treasure Enemy">
      <Class>Character</Class>
      <DisplayId>Treasure Mimic</DisplayId>
      <Enemy />
      <AnimatedTexture>
        <File>exaltChars16x16rEncounters</File>
        <Index>48</Index>
      </AnimatedTexture>
      <HitSound>monster/rocks_hit</HitSound>
      <DeathSound>monster/rocks_death</DeathSound>
      <Size>150</Size>
      <ShadowSize>50</ShadowSize>
      <MaxHitPoints>2000</MaxHitPoints>
      <Defense>10</Defense>
      <Exp>195</Exp>
      <BXP>926</BXP>
      <Projectile id="0">
        <ObjectId>Golden Coin</ObjectId>
        <Speed>50</Speed>
        <Damage>75</Damage>
        <LifetimeMS>1000</LifetimeMS>
        <Size>100</Size>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Ruby</ObjectId>
        <Speed>50</Speed>
        <Damage>90</Damage>
        <LifetimeMS>2000</LifetimeMS>
        <Size>100</Size>
      </Projectile>
      <KillStat stat="StructureKills" />
      <Labels>ENEMY,MINION,MINION_MID</Labels>
      <SpecialSpawn category="Heroic_Orb_Mid">Heroic Orb</SpecialSpawn>
      <SpecialSpawn category="Defense_Orb">Orb of Defense</SpecialSpawn>
      <SpecialSpawn category="Frenzy_Orb">Orb of Frenzy</SpecialSpawn>
      <SpecialSpawn category="Damage_Orb">Orb of Damage</SpecialSpawn>
      <SpecialSpawn category="Range_Orb">Orb of Range</SpecialSpawn>
      <SpecialSpawn category="Speed_Orb">Orb of Speed</SpecialSpawn>
      <SpecialSpawn category="Swarm_Spider_Mid_Spawner">Swarm Spider Mid Spawner</SpecialSpawn>
      <SpecialSpawn category="Swarm_Spirit_Snake_Spawner">Swarm Spirit Snake Spawner</SpecialSpawn>
    </Object>
  <Object type="0x1e43" id="Log Trap Clockwise">
      <Class>Character</Class>
      <DisplayId>Log Trap</DisplayId>
      <Enemy />
      <Texture>
        <File>exaltLofiObjBig</File>
        <Index>0x6a</Index>
      </Texture>
      <Invincible />
      <AltTexture id="1">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x6b</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x6c</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="3">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x6d</Index>
        </Texture>
      </AltTexture>
      <Size>100</Size>
      <ShadowSize>50</ShadowSize>
      <Projectile id="0">
        <ObjectId>Invisible</ObjectId>
        <Speed>50</Speed>
        <Damage>50</Damage>
        <LifetimeMS>100</LifetimeMS>
        <Size>0</Size>
        <MultiHit />
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="Treasure Rat" type="0x5e1d" from="caveOfAThousandTreasures" sha="7b4303ee" -->
  <Object type="0x5e1e" id="Treasure Flame Trap">
      <Class>GameObject</Class>
      <DisplayId>Flame Trap</DisplayId>
      <Enemy />
      <DrawOnGround />
      <Invincible />
      <Texture>
        <File>invisible</File>
        <Index>0</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x204</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x205</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="3">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x206</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="4">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x207</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="5">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x208</Index>
        </Texture>
      </AltTexture>
      <Projectile id="0">
        <ObjectId>Invisible</ObjectId>
        <Damage>50</Damage>
        <Speed>0</Speed>
        <LifetimeMS>200</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt4">
          <StyleStep altTextureId="4">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt5">
          <StyleStep altTextureId="5">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x5e3b" id="Treasure Flame Trap Fast">
      <Class>GameObject</Class>
      <DisplayId>Flame Trap</DisplayId>
      <Enemy />
      <DrawOnGround />
      <Invincible />
      <Texture>
        <File>invisible</File>
        <Index>0</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x204</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x205</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="3">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x206</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="4">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x207</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="5">
        <Texture>
          <File>exaltLofiObj3</File>
          <Index>0x208</Index>
        </Texture>
      </AltTexture>
      <Projectile id="0">
        <ObjectId>Invisible</ObjectId>
        <Damage>50</Damage>
        <Speed>0</Speed>
        <LifetimeMS>200</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt4">
          <StyleStep altTextureId="4">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt5">
          <StyleStep altTextureId="5">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="Treasure Plunderer" type="0x5e2a" from="caveOfAThousandTreasures" sha="9004279d" -->
  <!--@exalt Object id="Treasure Robber" type="0x5e2b" from="caveOfAThousandTreasures" sha="dc032a21" -->
  <!--@exalt Object id="Golden Oryx Effigy" type="0x5e2c" from="caveOfAThousandTreasures" sha="e10d7d60" -->
  <!--@exalt Object id="Treasure Oryx Defender" type="0x5e3a" from="caveOfAThousandTreasures" sha="d21ff094" -->
  <!--@exalt Object id="Treasure Pot" type="0x5e3c" from="caveOfAThousandTreasures" sha="795f6813" -->
  <!--@exalt Object id="Boulder" type="0x5e3d" from="caveOfAThousandTreasures" sha="3b9050ef" -->
  <!--@exalt Object id="Boulder Spawner" type="0x5e3f" from="caveOfAThousandTreasures" sha="759e4c6f" -->
  <!--@exalt Object id="Gold Planet" type="0x5e4a" from="caveOfAThousandTreasures" sha="ddea8ca9" -->
  <!--@exalt Object id="Realm Portal Opener" type="0x5e4b" from="caveOfAThousandTreasures" sha="a5e0de0f" -->
  <!--@exalt Object id="Treasure Rocks" type="0x5e4e" from="caveOfAThousandTreasures" sha="3278c719" -->
</Objects>
<!-- Last modified by raymond at 7:52 PM EST December 23rd, 2026 -->
