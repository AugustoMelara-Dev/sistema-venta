# Sitio del Sistema de Venta: páginas estáticas servidas con Caddy (Railway pone el puerto en PORT).
FROM caddy:2-alpine
COPY Caddyfile /etc/caddy/Caddyfile
COPY index.html 404.html estilos.css favicon.svg marca.svg robots.txt sitemap.xml /srv/
COPY img /srv/img
