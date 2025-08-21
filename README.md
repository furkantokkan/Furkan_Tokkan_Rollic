# 🎮 BusJam Level Editor - User Guide

## 📝 Overview
The BusJam Level Editor is a custom Unity tool for creating and managing game levels visually without writing code.

## 🚀 Getting Started

### Opening the Editor
1. In Unity, go to the top menu
2. Navigate to **Tools → BusJam → Level Editor**
3. The editor window will open

## 📚 Editor Sections

### 1️⃣ Database & Level Section
This section manages your level database and individual levels.

- **Level Database**: Select or assign your level database asset
- **Target LevelData**: Choose which level to edit from the dropdown
- **Create Level**: Creates a new level and adds it to the database
- **Delete Level**: Removes the current level from the database
- **Test Level**: Instantly playtest your level in Play Mode

### 2️⃣ Level Settings
Configure the core parameters of your level.

- **Width/Height**: Set grid dimensions (1-10 cells)
- **Time Limit (sec)**: Set the time limit for level completion
- **Bus Order**: Define the sequence of buses that will arrive
  - Click dropdown to select bus color
  - Use ▲/▼ arrows to reorder
  - Use ✕ to remove a bus
  - Click "Add Bus" to add more buses
  - Click "Clear Buses" to remove all

### 3️⃣ Palette
Color palette for painting the grid.

**Available Tiles:**
- **Empty** (Black) - No tile, characters cannot walk here
- **Tile** (Gray) - Walkable floor tile
- **Red/Green/Pink/Blue/Yellow/Teal/Purple** - Colored character spawn points

**Quick Actions:**
- **Fill Tiles**: Fill entire grid with walkable tiles
- **Clear All**: Clear the entire grid to empty

### 4️⃣ Grid Editor
The main canvas where you design your level.

**Controls:**
- **Left Click**: Paint selected color from palette
- **Right Click**: Clear tile (set to empty)
- **Click & Drag**: Paint continuously

## 🎨 Creating a Level - Step by Step

### Step 1: Setup Database
1. Create or select a Level Database asset
2. Click "Create Level" to add a new level

### Step 2: Configure Grid
1. Set Width and Height for your grid size
2. Set Time Limit (in seconds)
3. Click "Fill Tiles" to create walkable floor

### Step 3: Place Characters
1. Select a color from the palette (Red, Blue, Green, etc.)
2. Click on grid cells to place colored characters
3. Characters can only be placed on walkable tiles

### Step 4: Configure Bus Order
1. Click "Add Bus" to add a bus to the sequence
2. Select the bus color from dropdown
3. Add multiple buses as needed
4. Use arrows to reorder the sequence

### Step 5: Test Your Level
1. Click "Test Level" button
2. Unity will enter Play Mode with your level loaded
3. Test the gameplay
4. Return to edit mode to make adjustments

## 💡 Tips & Best Practices

### Level Design Tips
- **Front Row Access**: Ensure characters can reach the front row
- **Path Planning**: Leave clear paths between character groups
- **Bus Matching**: Number of characters should match bus capacity
- **Difficulty Balance**: Start with simple layouts, increase complexity
