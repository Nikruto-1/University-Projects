def normalize_trade(item):
    try:
        symbol = str(item['s'])
        price = float(item['p'])
        stamp = int(item['t'])
        volume = float(item.get('v', 0))
        if (
            not re.fullmatch(r'[A-Z][A-Z0-9.\-]{0,11}', symbol)
            or not math.isfinite(price)
            or price <= 0
            or not math.isfinite(volume)
            or volume < 0
            or stamp <= 0
        ):
            return None
        return {
            'type': 'trade',
            'symbol': symbol,
            'price': price,
            'volume': volume,
            'timestamp_ms': stamp,
            'timestamp_utc': datetime.fromtimestamp(
                stamp / 1000, timezone.utc
            ).isoformat(),
            'received_ms': int(time.time() * 1000),
            'source': 'Finnhub',
        }
    except (ValueError, TypeError, KeyError, OverflowError, OSError):
        return None
