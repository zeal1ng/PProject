import { useEffect, useRef, useState } from 'react'
import './App.css'

const API = 'http://localhost:5136/api'

function App() {
  const [stops, setStops] = useState([])
  const [routes, setRoutes] = useState([])
  const [schedule, setSchedule] = useState(null)
  const [search, setSearch] = useState('')
  const [stopOpen, setStopOpen] = useState(false)
  const [searchTouched, setSearchTouched] = useState(false)
  const [highlight, setHighlight] = useState(0)
  const [filters, setFilters] = useState({ stopId: '', direction: '' })
  const [selectedRoutes, setSelectedRoutes] = useState([])
  const [fare, setFare] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const [refreshKey, setRefreshKey] = useState(0)
  const [view, setView] = useState('schedule')
  const [favorites, setFavorites] = useState([])
  const [favoritesLoading, setFavoritesLoading] = useState(() => Boolean(localStorage.getItem('authUser')))
  const [favoritesError, setFavoritesError] = useState('')
  const [favoriteBusy, setFavoriteBusy] = useState('')
  const [authUser, setAuthUser] = useState(() => {
    try {
      return JSON.parse(localStorage.getItem('authUser')) || null
    } catch {
      return null
    }
  })
  const [authOpen, setAuthOpen] = useState(false)
  const [authMode, setAuthMode] = useState('login')
  const [authForm, setAuthForm] = useState({ fullName: '', email: '', password: '' })
  const [authError, setAuthError] = useState('')
  const [authLoading, setAuthLoading] = useState(false)
  const comboboxRef = useRef(null)

  const authToken = authUser?.token

  useEffect(() => {
    if (!stopOpen) return
    const handleClick = event => {
      if (comboboxRef.current && !comboboxRef.current.contains(event.target)) setStopOpen(false)
    }
    document.addEventListener('mousedown', handleClick)
    return () => document.removeEventListener('mousedown', handleClick)
  }, [stopOpen])

  useEffect(() => {
    const controller = new AbortController()
    fetch(`${API}/voat/stops`, { signal: controller.signal })
      .then(response => {
        if (!response.ok) throw new Error('stops')
        return response.json()
      })
      .then(data => setStops(data))
      .catch(() => {
        if (!controller.signal.aborted) setError('Не удалось загрузить список остановок')
      })
    return () => controller.abort()
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    fetch(`${API}/voat/fare`, { signal: controller.signal })
      .then(response => {
        if (!response.ok) throw new Error('fare')
        return response.json()
      })
      .then(data => setFare(data))
      .catch(() => {
        if (!controller.signal.aborted) setFare(null)
      })
    return () => controller.abort()
  }, [])

  useEffect(() => {
    if (!authToken)
      return

    const controller = new AbortController()
    fetch(`${API}/favorites`, {
      headers: { Authorization: `Bearer ${authToken}` },
      signal: controller.signal,
    })
      .then(response => {
        if (!response.ok) throw new Error('favorites')
        return response.json()
      })
      .then(data => {
        setFavorites(data)
        setFavoritesError('')
      })
      .catch(() => {
        if (!controller.signal.aborted) setFavoritesError('Не удалось загрузить избранное')
      })
      .finally(() => {
        if (!controller.signal.aborted) setFavoritesLoading(false)
      })
    return () => controller.abort()
  }, [authToken])

  useEffect(() => {
    if (!filters.stopId)
      return

    const controller = new AbortController()
    fetch(`${API}/voat/routes?stopId=${filters.stopId}`, { signal: controller.signal })
      .then(response => {
        if (!response.ok) throw new Error('routes')
        return response.json()
      })
      .then(data => setRoutes(data))
      .catch(() => {
        if (!controller.signal.aborted) setError('Не удалось загрузить направления')
      })
    return () => controller.abort()
  }, [filters.stopId, refreshKey])

  useEffect(() => {
    if (!filters.stopId)
      return

    const controller = new AbortController()
    const params = new URLSearchParams({ stopId: filters.stopId })
    if (filters.direction) params.set('direction', filters.direction)

    fetch(`${API}/voat/schedule?${params}`, { signal: controller.signal })
      .then(response => {
        if (!response.ok) throw new Error('schedule')
        return response.json()
      })
      .then(data => setSchedule(data))
      .catch(() => {
        if (!controller.signal.aborted) setError('Не удалось получить расписание')
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [filters.stopId, filters.direction, refreshKey])

  const selectedId = Number(filters.stopId)
  const query = search.trim().toLowerCase()
  const visibleStops = !searchTouched
    ? stops
    : stops.filter(stop => stop.name.toLowerCase().includes(query))

  const pickStop = stop => {
    setSchedule(null)
    setRoutes([])
    setError('')
    setSearch(stop.name)
    setSearchTouched(false)
    setStopOpen(false)
    setHighlight(0)
    setSelectedRoutes([])
    if (stop.id === selectedId) return
    setLoading(true)
    setFilters({ stopId: String(stop.id), direction: '' })
  }
  const directions = [...new Set(routes.map(route => route.directionId))].sort((a, b) => a - b)
  const visibleRoutes = routes.filter(route =>
    !filters.direction || route.directionId === Number(filters.direction)
  )
  const routeCubes = [...new Map(visibleRoutes.map(route => [`${route.transport}:${route.routeNumber}`, route])).values()]
  const visibleItems = schedule
    ? schedule.items.filter(item => selectedRoutes.length === 0 || selectedRoutes.includes(`${item.transport}:${item.routeNumber}`))
    : []
  const toggleRoute = key =>
    setSelectedRoutes(prev =>
      prev.includes(key) ? prev.filter(value => value !== key) : [...prev, key]
    )
  const transportLabel = transport => transport === 'trolleybus' ? 'Троллейбус' : 'Автобус'
  const formatFare = value => (typeof value === 'number' ? `${value.toFixed(2)} Br` : null)
  const isExpress = routeNumber =>
    /^26\s*[АA]\s*-?\s*[ТT]/i.test((routeNumber || '').trim())
  const fareForItem = item => {
    if (!fare) return null
    if (isExpress(item.routeNumber) && typeof fare.expressRoute === 'number') return fare.expressRoute
    return typeof fare.conductor === 'number' ? fare.conductor : fare.driver
  }

  const routeGroups = []
  const groupIndex = new Map()
  for (const item of visibleItems) {
    const key = `${item.transport}:${item.routeNumber}:${item.directionId}`
    let group = groupIndex.get(key)
    if (!group) {
      group = {
        key,
        transport: item.transport,
        routeNumber: item.routeNumber,
        routeName: item.routeName,
        routeDescription: item.routeDescription,
        direction: item.direction,
        directionId: item.directionId,
        price: formatFare(fareForItem(item)),
        hours: new Map(),
      }
      groupIndex.set(key, group)
      routeGroups.push(group)
    }
    const hour = item.time.slice(0, 2)
    if (!group.hours.has(hour)) group.hours.set(hour, [])
    group.hours.get(hour).push(item)
  }

  const favoriteForGroup = group =>
    favorites.find(favorite =>
      favorite.stopId === Number(filters.stopId) &&
      favorite.transport === group.transport &&
      favorite.routeNumber === group.routeNumber &&
      favorite.directionId === Number(group.directionId)
    )

  const openAuth = mode => {
    setAuthMode(mode)
    setAuthError('')
    setAuthOpen(true)
  }
  const closeAuth = () => {
    setAuthOpen(false)
    setAuthError('')
  }
  const switchAuth = mode => {
    setAuthMode(mode)
    setAuthError('')
  }
  const submitAuth = async event => {
    event.preventDefault()
    setAuthError('')
    setAuthLoading(true)
    try {
      const path = authMode === 'login' ? 'login' : 'register'
      const body = authMode === 'login'
        ? { email: authForm.email.trim(), password: authForm.password }
        : { fullName: authForm.fullName.trim(), email: authForm.email.trim(), password: authForm.password }
      const response = await fetch(`${API}/auth/${path}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
      })
      const data = await response.json().catch(() => null)
      if (!response.ok) {
        setAuthError(data?.message || 'Не удалось выполнить действие')
        return
      }
      const user = { token: data.token, email: data.email, fullName: data.fullName }
      localStorage.setItem('authUser', JSON.stringify(user))
      setAuthUser(user)
      setFavoritesLoading(true)
      setAuthForm({ fullName: '', email: '', password: '' })
      setAuthOpen(false)
    } catch {
      setAuthError('Сервер недоступен')
    } finally {
      setAuthLoading(false)
    }
  }
  const logout = () => {
    localStorage.removeItem('authUser')
    setAuthUser(null)
    setFavorites([])
    setFavoritesLoading(false)
    setView('schedule')
  }

  const deleteFavorite = async favorite => {
    if (!authToken) return
    setFavoriteBusy(`del:${favorite.id}`)
    try {
      const response = await fetch(`${API}/favorites/${favorite.id}`, {
        method: 'DELETE',
        headers: { Authorization: `Bearer ${authToken}` },
      })
      if (!response.ok && response.status !== 404) throw new Error('delete')
      setFavorites(prev => prev.filter(item => item.id !== favorite.id))
    } catch {
      setError('Не удалось убрать из избранного')
    } finally {
      setFavoriteBusy('')
    }
  }

  const toggleFavorite = async group => {
    if (!authUser) {
      openAuth('login')
      return
    }

    const existing = favoriteForGroup(group)
    if (existing) {
      await deleteFavorite(existing)
      return
    }

    setFavoriteBusy(`add:${group.key}`)
    try {
      const payload = {
        stopId: Number(filters.stopId),
        stopName: schedule?.stop?.name || search,
        transport: group.transport,
        routeNumber: group.routeNumber,
        routeName: group.routeName,
        routeDescription: group.routeDescription,
        directionId: Number(group.directionId),
        direction: group.direction,
      }
      const response = await fetch(`${API}/favorites`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Authorization: `Bearer ${authUser.token}`,
        },
        body: JSON.stringify(payload),
      })
      if (!response.ok) throw new Error('add')
      const created = await response.json()
      setFavorites(prev => (prev.some(item => item.id === created.id) ? prev : [...prev, created]))
    } catch {
      setError('Не удалось добавить в избранное')
    } finally {
      setFavoriteBusy('')
    }
  }

  const openFavorite = favorite => {
    const stop = stops.find(item => item.id === favorite.stopId)
    const direction = favorite.directionId === null || favorite.directionId === undefined
      ? ''
      : String(favorite.directionId)
    const sameStop = filters.stopId === String(favorite.stopId)
    const sameDirection = filters.direction === direction

    setView('schedule')
    setSearch(stop?.name || favorite.stopName)
    setSearchTouched(false)
    setStopOpen(false)
    setError('')
    setSelectedRoutes([`${favorite.transport}:${favorite.routeNumber}`])

    if (sameStop && sameDirection) {
      if (!schedule) {
        setLoading(true)
        setRefreshKey(value => value + 1)
      }
      return
    }

    setSchedule(null)
    if (!sameStop) setRoutes([])
    setLoading(true)
    setFilters({ stopId: String(favorite.stopId), direction })
  }

  return (
    <main>
      <header>
        <div>
          <span className="brand-mark">B</span>
          <strong>Витебск · Транспорт</strong>
        </div>
        <nav className="main-nav">
          <button
            type="button"
            className={view === 'schedule' ? 'active' : ''}
            onClick={() => setView('schedule')}
          >
            Расписание
          </button>
          <button
            type="button"
            className={view === 'favorites' ? 'active' : ''}
            onClick={() => setView('favorites')}
          >
            Избранное{favorites.length > 0 ? ` (${favorites.length})` : ''}
          </button>
        </nav>
        <div className="header-actions">
          {authUser ? (
            <>
              <span className="user-name">{authUser.fullName}</span>
              <button className="ghost" type="button" onClick={logout}>Выйти</button>
            </>
          ) : (
            <>
              <button className="secondary" type="button" onClick={() => openAuth('login')}>Вход</button>
              <button className="secondary" type="button" onClick={() => openAuth('register')}>Регистрация</button>
            </>
          )}
        </div>
      </header>

      {view === 'schedule' ? (
        <>
          <section className="hero">
            <h1>Расписание транспорта Витебскоблавтотранс</h1>
            <div className="search-panel">
              <label className="stop-combobox">
                Остановка
                <div className="combobox" ref={comboboxRef}>
                  <input
                    value={search}
                    placeholder="Начните вводить название"
                    autoComplete="off"
                    onFocus={() => {
                      setStopOpen(true)
                      setSearchTouched(false)
                      setHighlight(0)
                    }}
                    onChange={e => {
                      setSearch(e.target.value)
                      setSearchTouched(true)
                      setStopOpen(true)
                      setHighlight(0)
                    }}
                    onKeyDown={e => {
                      if (e.key === 'ArrowDown') {
                        e.preventDefault()
                        setStopOpen(true)
                        setHighlight(h => Math.min(h + 1, visibleStops.length - 1))
                      } else if (e.key === 'ArrowUp') {
                        e.preventDefault()
                        setHighlight(h => Math.max(h - 1, 0))
                      } else if (e.key === 'Enter' && stopOpen && visibleStops[highlight]) {
                        e.preventDefault()
                        pickStop(visibleStops[highlight])
                      } else if (e.key === 'Escape') {
                        setStopOpen(false)
                      }
                    }}
                  />
                  {stopOpen && (
                    <ul className="combobox-menu" role="listbox">
                      {visibleStops.length === 0 ? (
                        <li className="combobox-empty">Ничего не найдено</li>
                      ) : visibleStops.map((stop, index) => (
                        <li
                          key={stop.id}
                          role="option"
                          aria-selected={stop.id === selectedId}
                          className={`combobox-option${stop.id === selectedId ? ' selected' : ''}${index === highlight ? ' active' : ''}`}
                          onMouseDown={e => e.preventDefault()}
                          onMouseEnter={() => setHighlight(index)}
                          onClick={() => pickStop(stop)}
                        >
                          {stop.name}
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
              </label>
              <label>
                Направление
                <select value={filters.direction} onChange={e => {
                  setSchedule(null)
                  setError('')
                  setLoading(true)
                  setFilters({ ...filters, direction: e.target.value })
                }}>
                  <option value="">Все направления</option>
                  {directions.map(id => <option key={id} value={id}>Направление {id}</option>)}
                </select>
              </label>
            </div>
            {routeCubes.length > 0 && (
              <div className="bus-picker">
                <p className="bus-picker-title">Транспорт</p>
                <div className="bus-chips">
                  {routeCubes.map(route => {
                    const key = `${route.transport}:${route.routeNumber}`
                    const active = selectedRoutes.includes(key)
                    return (
                      <button
                        key={key}
                        type="button"
                        className={`bus-chip ${route.transport === 'trolleybus' ? 'trolley' : 'bus'}${active ? ' active' : ''}`}
                        title={route.routeName}
                        aria-pressed={active}
                        onClick={() => toggleRoute(key)}
                      >
                        {route.routeNumber || route.routeName}
                      </button>
                    )
                  })}
                </div>
              </div>
            )}
          </section>

          {error && <p className="error schedule-error">{error}</p>}

          <section className="schedule">
            {schedule ? (
              <>
                <div className="section-heading">
                  <h2>{schedule.stop.name}</h2>
                  <span>
                    {schedule.date} · {visibleItems.length} рейсов
                    {selectedRoutes.length > 0 ? ` · Транспорт ${selectedRoutes.map(key => key.split(':').slice(1).join(':')).join(', ')}` : ''}
                  </span>
                </div>
                {fare && (
                  <p className="fare-note">
                    Проезд:{' '}
                    {formatFare(fare.conductor) && <>у кондуктора — {formatFare(fare.conductor)}</>}
                    {formatFare(fare.conductor) && formatFare(fare.driver) && ' · '}
                    {formatFare(fare.driver) && <>у водителя — {formatFare(fare.driver)}</>}
                    {formatFare(fare.expressRoute) && <> · маршрут 26А-Т — {formatFare(fare.expressRoute)}</>}
                  </p>
                )}
                {loading && <p className="loading">Обновляем расписание…</p>}
                {visibleItems.length === 0 ? (
                  <div className="empty">По выбранным фильтрам рейсов нет</div>
                ) : (
                  <div className="route-grid">
                    {routeGroups.map(group => {
                      const favorite = favoriteForGroup(group)
                      const busyKey = favorite ? `del:${favorite.id}` : `add:${group.key}`
                      return (
                        <article
                          className={`route-card ${group.transport === 'trolleybus' ? 'trolley' : 'bus'}`}
                          key={group.key}
                        >
                          <div className="route-card-head">
                            <div className="route-card-title">
                              <span className="route-number">{group.routeNumber || group.routeName}</span>
                              <span className="route-name">{transportLabel(group.transport)} · {group.direction}</span>
                              {group.price && <span className="route-price">{group.price}</span>}
                              <button
                                type="button"
                                className={`fav-button${favorite ? ' active' : ''}`}
                                title={favorite ? 'Убрать из избранного' : 'Добавить в избранное'}
                                aria-pressed={Boolean(favorite)}
                                disabled={favoriteBusy === busyKey}
                                onClick={() => toggleFavorite(group)}
                              >
                                {favorite ? '★' : '☆'}
                              </button>
                            </div>
                            <small className="route-card-desc">{group.routeDescription}</small>
                          </div>
                          <div className="route-hours">
                            {[...group.hours.entries()].map(([hour, items]) => (
                              <div className="hour-group" key={hour}>
                                <span className="hour-label">{hour}</span>
                                <div className="hour-minutes">
                                  {items.map((item, index) => (
                                    <span
                                      className={`minute${item.note ? ' noted' : ''}`}
                                      key={`${item.time}-${index}`}
                                      title={item.note || undefined}
                                    >
                                      {item.time.slice(3)}
                                    </span>
                                  ))}
                                </div>
                              </div>
                            ))}
                          </div>
                        </article>
                      )
                    })}
                  </div>
                )}
              </>
            ) : (
              <div className="empty">Выберите остановку, чтобы увидеть расписание</div>
            )}
          </section>
        </>
      ) : (
        <section className="schedule favorites-page">
          <div className="section-heading">
            <h2>Избранное</h2>
            <span>
              {authUser
                ? `${favorites.length} сохранено`
                : 'Войдите, чтобы сохранять маршруты'}
            </span>
          </div>

          {favoritesError && <p className="error">{favoritesError}</p>}

          {!authUser ? (
            <div className="empty">
              <p>Войдите в аккаунт, чтобы видеть свои избранные маршруты.</p>
              <button className="secondary" type="button" onClick={() => openAuth('login')}>Войти</button>
            </div>
          ) : favoritesLoading ? (
            <p className="loading">Загружаем избранное…</p>
          ) : favorites.length === 0 ? (
            <div className="empty">
              Пока нет избранного. Откройте расписание и нажмите ☆ на нужном маршруте.
            </div>
          ) : (
            <div className="route-grid">
              {favorites.map(favorite => (
                <article
                  className={`route-card ${favorite.transport === 'trolleybus' ? 'trolley' : 'bus'}`}
                  key={favorite.id}
                >
                  <div className="route-card-head">
                    <div className="route-card-title">
                      <span className="route-number">{favorite.routeNumber || favorite.routeName}</span>
                      <span className="route-name">{transportLabel(favorite.transport)} · {favorite.direction}</span>
                      <button
                        type="button"
                        className="fav-button active"
                        title="Убрать из избранного"
                        disabled={favoriteBusy === `del:${favorite.id}`}
                        onClick={() => deleteFavorite(favorite)}
                      >
                        ★
                      </button>
                    </div>
                    <small className="route-card-desc">Остановка: {favorite.stopName}</small>
                    <small className="route-card-desc">{favorite.routeDescription}</small>
                  </div>
                  <button className="favorite-open" type="button" onClick={() => openFavorite(favorite)}>
                    Показать расписание
                  </button>
                </article>
              ))}
            </div>
          )}
        </section>
      )}

      {authOpen && (
        <div
          className="modal-backdrop"
          onMouseDown={event => {
            if (event.target === event.currentTarget) closeAuth()
          }}
        >
          <div className="modal auth-modal">
            <div className="auth-tabs">
              <button
                type="button"
                className={authMode === 'login' ? 'active' : ''}
                onClick={() => switchAuth('login')}
              >
                Вход
              </button>
              <button
                type="button"
                className={authMode === 'register' ? 'active' : ''}
                onClick={() => switchAuth('register')}
              >
                Регистрация
              </button>
            </div>
            <form className="auth-form" onSubmit={submitAuth}>
              {authMode === 'register' && (
                <label>
                  Имя
                  <input
                    value={authForm.fullName}
                    onChange={event => setAuthForm({ ...authForm, fullName: event.target.value })}
                    autoComplete="name"
                    required
                  />
                </label>
              )}
              <label>
                Email
                <input
                  type="email"
                  value={authForm.email}
                  onChange={event => setAuthForm({ ...authForm, email: event.target.value })}
                  autoComplete="email"
                  required
                />
              </label>
              <label>
                Пароль
                <input
                  type="password"
                  value={authForm.password}
                  onChange={event => setAuthForm({ ...authForm, password: event.target.value })}
                  autoComplete={authMode === 'login' ? 'current-password' : 'new-password'}
                  minLength={6}
                  required
                />
              </label>
              {authError && <p className="error">{authError}</p>}
              <button type="submit" disabled={authLoading}>
                {authLoading
                  ? 'Подождите…'
                  : authMode === 'login' ? 'Войти' : 'Зарегистрироваться'}
              </button>
            </form>
          </div>
        </div>
      )}
    </main>
  )
}

export default App
