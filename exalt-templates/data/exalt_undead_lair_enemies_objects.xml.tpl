<Objects>
  <!--@exalt Object id="Lair Spectral Skeleton" type="0x15c3" from="undeadLairObjects" sha="d3989d11" -->
  <Object type="0x77a5" id="Lair Boomerang Trap">
      <Group>Lair Traps</Group>
      <Enemy />
      <Class>Character</Class>
      <Texture>
        <File>undeadLairObjects8x8</File>
        <Index>0x0e</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>0x65</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>0x64</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <Invincible />
      <DrawOnGround />
      <NoMiniMap />
      <HealthBar>-1</HealthBar>
      <Projectile id="0">
        <ObjectId>UDL Orange Magic</ObjectId>
        <Damage>100</Damage>
        <Speed>80</Speed>
        <LifetimeMS>1000</LifetimeMS>
        <Boomerang />
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x77a6" id="Lair Silence Trap">
      <Group>Lair Traps</Group>
      <Enemy />
      <Class>Character</Class>
      <Texture>
        <File>undeadLairObjects8x8</File>
        <Index>0x0f</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>0x67</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>0x66</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <Invincible />
      <DrawOnGround />
      <NoMiniMap />
      <HealthBar>-1</HealthBar>
      <Projectile id="0">
        <ObjectId>UDL Blue Magic</ObjectId>
        <Damage>50</Damage>
        <Speed>80</Speed>
        <LifetimeMS>1000</LifetimeMS>
        <ConditionEffect duration="3">Silenced</ConditionEffect>
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
</Objects>
<!-- Last modified by raymond at 12:52 AM EST December 6th, 2026 -->
