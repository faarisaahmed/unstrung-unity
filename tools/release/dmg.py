# dmgbuild settings: dmgbuild -s dmg.py -D app=<app> -D art=<folder> UNSTRUNG out.dmg
app = defines['app']; art = defines['art']
format = 'ULMO'; filesystem = 'HFS+'; files = [app]; symlinks = {'Applications': '/Applications'}
icon = art + '/app.icns'; background = art + '/dmg.png'; window_rect = ((200, 160), (640, 448))
icon_locations = {'UNSTRUNG.app': (170, 235), 'Applications': (470, 235)}
default_view = 'icon-view'; icon_size = 128; text_size = 14; show_toolbar = show_status_bar = show_tab_view = show_pathbar = show_sidebar = False
