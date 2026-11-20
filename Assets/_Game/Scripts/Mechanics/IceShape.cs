using UnityEngine;

namespace SunnyFishing
{
    /// <summary>Băng nhiều ô từ PF_Ice (1 ô): đặt Cells, nhân bản Visual/Block cho từng ô (xen kẽ mesh A/B theo ô bàn cờ,
    /// xoay để vết nứt không lặp), số đếm đặt ở ô đầu tiên. Giống cách dựng tay các màn cũ.</summary>
    public static class IceShape
    {
        public static void Apply(Obstacle ice, Vector2Int[] cells, Mesh altMesh)
        {
            if (cells == null || cells.Length == 0) return;
            ice.SetCells(cells);
            var block = ice.transform.Find("Visual/Block");
            if (block == null) return;
            var mainMesh = block.GetComponent<MeshFilter>().sharedMesh;
            for (int i = 0; i < cells.Length; i++)
            {
                var b = i == 0 ? block : Object.Instantiate(block, block.parent);
                b.name = i == 0 ? "Block" : "Block_" + i;
                PlaceBlock(b, cells[i], mainMesh, altMesh);
            }
            var label = ice.transform.Find("Label");
            if (label != null) label.localPosition = new Vector3(cells[0].x, label.localPosition.y, cells[0].y);
        }

        private static void PlaceBlock(Transform b, Vector2Int cell, Mesh mainMesh, Mesh altMesh)
        {
            bool odd = ((cell.x + cell.y) & 1) == 1;
            b.localPosition = new Vector3(cell.x, 0f, cell.y);
            float turn = ((cell.x * 3 + cell.y * 5) & 1) == 1 ? 180f : 0f;
            b.localRotation = Quaternion.Euler(0f, (odd ? 90f : 0f) + turn, 0f);
            if (odd && altMesh != null) b.GetComponent<MeshFilter>().sharedMesh = altMesh;
            else b.GetComponent<MeshFilter>().sharedMesh = mainMesh;
        }
    }
}
