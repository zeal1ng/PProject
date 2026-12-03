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
  const comboboxRef = useRef(null)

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
  }, [filters.stopId])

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
  }, [filters.stopId, filters.direction])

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

  return (
    <main>
      <header>
        <div>
          <span className="brand-mark">B</span>
          <strong>Витебск · Автобусы</strong>
        </div>
      </header>

      <section className="hero">
        <p className="eyebrow">Данные raspis.voat.by</p>
        <h1>Расписание автобусов Витебска</h1>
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
              setSelectedRoutes([])
              setFilters({ ...filters, direction: e.target.value })
            }}>
              <option value="">Все направления</option>
              {directions.map(id => <option key={id} value={id}>Направление {id}</option>)}
            </select>
          </label>
        </div>
        {routeCubes.length > 0 && (
          <div className="bus-picker">
            <p className="bus-picker-title">Автобусы</p>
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
                {selectedRoutes.length > 0 ? ` · Автобусы ${selectedRoutes.map(key => key.split(':').slice(1).join(':')).join(', ')}` : ''}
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
              <div className="trip-grid">
                {visibleItems.map((item, index) => (
                  <article className={`trip-card ${item.transport === 'trolleybus' ? 'trolley' : 'bus'}`} key={`${item.routeId}-${item.time}-${index}`}>
                    <div className="trip-time">
                      <strong>{item.time}</strong>
                      <span>{schedule.date}</span>
                    </div>
                    <div className="trip-route">
                      <strong>{item.routeName}</strong>
                      <small>{item.routeDescription}</small>
                    </div>
                    <div className="trip-meta">
                      <span>{transportLabel(item.transport)} · {item.direction}</span>
                      {item.note && <span>{item.note}</span>}
                    </div>
                    <div className="price">
                      <small>билет</small>
                      <strong>{formatFare(fareForItem(item)) ?? '—'}</strong>
                    </div>
                  </article>
                ))}
              </div>
            )}
          </>
        ) : (
          <div className="empty">Выберите остановку, чтобы увидеть расписание</div>
        )}
      </section>
    </main>
  )
}

export default App
