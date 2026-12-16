using System;
using System.Collections.Generic;

using Euc3D = BRIDGES.Geometry.Euclidean3D;


namespace BRIDGES.DataStructures.PolyhedralMeshes.HalfedgeMeshes
{
    public partial class HalfedgeMeshExtensions
    {
        #region VTraits : IPositionTrait; FTraits : ITriangularTrait

        /// <summary>
        /// Computes the cotan weight associated with the edge.
        /// </summary>
        /// <param name="edge"> The edge to operate from. </param>
        /// <returns> The value of the cotan weight. </returns>
        /// <exception cref="ArgumentException"> The edge is not manifold. </exception>
        public static double CotanWeight<VTraits, HTraits, ETraits, FTraits>(this HalfedgeMesh<VTraits, HTraits, ETraits, FTraits>.Edge edge)
            where VTraits : VertexTraits.IPositionTrait
            where FTraits : FaceTraits.ITriangularTrait
        {
            double cotanWeight = 0d;

            HalfedgeMesh<VTraits, HTraits, ETraits, FTraits>.Halfedge halfedge = edge.CorrespondingHalfedge;
            if (halfedge.AdjacentFace != null)
            {
                cotanWeight += 0.5 * Euc3D.Polygon.Cotan(halfedge.Next.End.Traits.Position, halfedge.Start.Traits.Position, halfedge.End.Traits.Position);
            }

            HalfedgeMesh<VTraits, HTraits, ETraits, FTraits>.Halfedge pair = halfedge.Pair;
            if (pair.AdjacentFace != null)
            {
                cotanWeight += 0.5 * Euc3D.Polygon.Cotan(pair.Next.End.Traits.Position, pair.Start.Traits.Position, pair.End.Traits.Position);
            }

            return cotanWeight;
        }

        #endregion
    }
}
